using ParcelBox.Application.Common.Results;
using ParcelBox.Application.DTOs.Notifications;
using ParcelBox.Application.DTOs.Recovery;
using ParcelBox.Application.Enums;
using ParcelBox.Application.Interfaces.Persistence;
using ParcelBox.Application.Interfaces.Repositories;
using ParcelBox.Application.Interfaces.Services;
using ParcelBox.Domain.Lockers.Enums;
using ParcelBox.Domain.Lockers.Models;
using ParcelBox.Domain.Parcels.Enums;
using ParcelBox.Domain.Parcels.Models;
using ParcelBox.Domain.Recovery.Enums;
using ParcelBox.Domain.Recovery.Models;

namespace ParcelBox.Application.Services;

public sealed class RecoveryService : IRecoveryService
{
    private const int MaxOperatorNameLength = 64;
    private const int MaxNoteLength = 256;

    private readonly IParcelRepository _parcels;
    private readonly ICompartmentRepository _compartments;
    private readonly IRecoveryRecordRepository _recoveryRecords;
    private readonly IPickupAccessRepository _pickupAccesses;
    private readonly IPickupAccessService _pickupAccess;
    private readonly INotificationService _notifications;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public RecoveryService(IParcelRepository parcels, ICompartmentRepository compartments, IRecoveryRecordRepository recoveryRecords, IPickupAccessRepository pickupAccesses, IPickupAccessService pickupAccess, INotificationService notifications, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _parcels = parcels;
        _compartments = compartments;
        _recoveryRecords = recoveryRecords;
        _pickupAccesses = pickupAccesses;
        _pickupAccess = pickupAccess;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<Result<ResolveStorageResultDto, RecoveryOperationError>> ResolveStorageAsync(ResolveStorageInputDto input, CancellationToken cancellationToken)
    {
        var inputError = ValidateStorageInput(input);

        if (inputError != RecoveryOperationError.None)
        {
            return StorageFailure(inputError);
        }

        var parcel = await _parcels.GetByIdAsync(input.ParcelId, cancellationToken);

        if (parcel.Id == Guid.Empty)
        {
            return StorageFailure(RecoveryOperationError.ParcelNotFound);
        }

        if (parcel.Status != ParcelStatus.StoragePending)
        {
            return StorageFailure(RecoveryOperationError.OperationNotPending);
        }

        var compartment = await _compartments.GetByParcelIdAsync(parcel.Id, cancellationToken);
        var hasCompartment = compartment.Id != Guid.Empty;

        if (hasCompartment && compartment.Status != CompartmentStatus.Reserved)
        {
            return StorageFailure(RecoveryOperationError.CompartmentNotReserved);
        }

        if (!hasCompartment && input.Resolution != StorageResolution.CompartmentEmpty)
        {
            return StorageFailure(RecoveryOperationError.CompartmentNotLinked);
        }

        var operatorName = input.OperatorName.Trim();
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        var now = _timeProvider.GetUtcNow();
        var pickupCode = string.Empty;
        var failure = RecoveryOperationError.None;

        var committed = await _unitOfWork.TryExecuteInTransactionAsync(async transactionToken =>
        {
            // The conditional status change lets only one operator resolve the same parcel
            var claim = input.Resolution == StorageResolution.ParcelInside
                ? await _parcels.TryCompleteStorageAsync(parcel.Id, transactionToken)
                : await _parcels.TryResetStorageAsync(parcel.Id, transactionToken);

            if (claim != ClaimResult.Claimed)
            {
                failure = claim == ClaimResult.Conflict
                    ? RecoveryOperationError.AlreadyResolved
                    : RecoveryOperationError.PersistenceUnavailable;
                return false;
            }

            if (input.Resolution == StorageResolution.ParcelInside)
            {
                var preparation = await _pickupAccess.CreateAsync(parcel.Id, now, transactionToken);

                if (preparation.IsFailure)
                {
                    failure = RecoveryOperationError.PickupAccessInvalid;
                    return false;
                }

                pickupCode = preparation.Value.Code;
                ConfirmStorage(parcel, compartment, now);
            }
            else
            {
                RevertStorage(parcel, compartment, input.Resolution, note, now);
            }

            var record = CreateRecord(parcel, compartment, ToDecision(input.Resolution), operatorName, note, now);
            await _recoveryRecords.AddAsync(record, transactionToken);
            return true;
        }, cancellationToken);

        if (!committed)
        {
            return StorageFailure(failure == RecoveryOperationError.None
                ? RecoveryOperationError.PersistenceUnavailable
                : failure);
        }

        PickupMessageStatus? messageDelivery = null;

        if (input.Resolution == StorageResolution.ParcelInside)
        {
            // Sent only after commit; a failed message does not undo the operator's decision
            var notification = new PickupNotificationDto(parcel.RecipientPhone, parcel.TrackingCode, pickupCode);
            messageDelivery = await _notifications.SendPickupCodeAsync(notification, cancellationToken);
        }

        return Result<ResolveStorageResultDto, RecoveryOperationError>.Success(
            new ResolveStorageResultDto(
                parcel.TrackingCode,
                parcel.Status,
                hasCompartment ? compartment.Status : null,
                messageDelivery));
    }

    public async Task<Result<ResolvePickupResultDto, RecoveryOperationError>> ResolvePickupAsync(ResolvePickupInputDto input, CancellationToken cancellationToken)
    {
        var inputError = ValidatePickupInput(input);

        if (inputError != RecoveryOperationError.None)
        {
            return PickupFailure(inputError);
        }

        var parcel = await _parcels.GetByIdAsync(input.ParcelId, cancellationToken);

        if (parcel.Id == Guid.Empty)
        {
            return PickupFailure(RecoveryOperationError.ParcelNotFound);
        }

        if (parcel.Status != ParcelStatus.PickupPending)
        {
            return PickupFailure(RecoveryOperationError.OperationNotPending);
        }

        var compartment = await _compartments.GetByParcelIdAsync(parcel.Id, cancellationToken);

        if (compartment.Id == Guid.Empty)
        {
            return PickupFailure(RecoveryOperationError.CompartmentNotLinked);
        }

        if (compartment.Status != CompartmentStatus.Occupied)
        {
            return PickupFailure(RecoveryOperationError.CompartmentNotOccupied);
        }

        var operatorName = input.OperatorName.Trim();
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        var now = _timeProvider.GetUtcNow();
        var failure = RecoveryOperationError.None;

        var committed = await _unitOfWork.TryExecuteInTransactionAsync(async transactionToken =>
        {
            // The conditional status change lets only one operator resolve the same parcel.
            var claim = input.Resolution == PickupResolution.ParcelPickedUp
                ? await _parcels.TryCompletePickupAsync(parcel.Id, transactionToken)
                : await _parcels.TryResetPickupAsync(parcel.Id, transactionToken);

            if (claim != ClaimResult.Claimed)
            {
                failure = claim == ClaimResult.Conflict
                    ? RecoveryOperationError.AlreadyResolved
                    : RecoveryOperationError.PersistenceUnavailable;
                return false;
            }

            if (input.Resolution == PickupResolution.ParcelPickedUp)
            {
                await ConfirmPickupAsync(parcel, compartment, now, transactionToken);
            }
            else
            {
                // The recipient keeps the same pickup code and can try again.
                parcel.Status = ParcelStatus.Stored;
            }

            var record = CreateRecord(parcel, compartment, ToDecision(input.Resolution), operatorName, note, now);
            await _recoveryRecords.AddAsync(record, transactionToken);
            return true;
        }, cancellationToken);

        if (!committed)
        {
            return PickupFailure(failure == RecoveryOperationError.None
                ? RecoveryOperationError.PersistenceUnavailable
                : failure);
        }

        return Result<ResolvePickupResultDto, RecoveryOperationError>.Success(
            new ResolvePickupResultDto(parcel.TrackingCode, parcel.Status, compartment.Status));
    }

    public async Task<Result<ReturnCompartmentResultDto, RecoveryOperationError>> ReturnCompartmentToServiceAsync(ReturnCompartmentInputDto input, CancellationToken cancellationToken)
    {
        var inputError = ValidateOperatorInput(input.OperatorName, input.Note);

        if (inputError != RecoveryOperationError.None)
        {
            return ReturnFailure(inputError);
        }

        var compartment = await _compartments.GetByIdAsync(input.CompartmentId, cancellationToken);

        if (compartment.Id == Guid.Empty)
        {
            return ReturnFailure(RecoveryOperationError.CompartmentNotFound);
        }

        if (compartment.Status != CompartmentStatus.OutOfService)
        {
            return ReturnFailure(RecoveryOperationError.CompartmentNotOutOfService);
        }

        var operatorName = input.OperatorName.Trim();
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        var now = _timeProvider.GetUtcNow();
        var failure = RecoveryOperationError.None;

        var committed = await _unitOfWork.TryExecuteInTransactionAsync(async transactionToken =>
        {
            // The conditional status change lets only one operator return the same compartment.
            var claim = await _compartments.TryReturnToServiceAsync(compartment.Id, transactionToken);

            if (claim != ClaimResult.Claimed)
            {
                failure = claim == ClaimResult.Conflict
                    ? RecoveryOperationError.AlreadyResolved
                    : RecoveryOperationError.PersistenceUnavailable;
                return false;
            }

            compartment.Status = CompartmentStatus.Available;
            compartment.OutOfServiceReason = null;
            compartment.OutOfServiceSince = null;

            var record = CreateCompartmentRecord(compartment, RecoveryDecision.CompartmentReturnedToService, operatorName, note, now);
            await _recoveryRecords.AddAsync(record, transactionToken);
            return true;
        }, cancellationToken);

        if (!committed)
        {
            return ReturnFailure(failure == RecoveryOperationError.None
                ? RecoveryOperationError.PersistenceUnavailable
                : failure);
        }

        return Result<ReturnCompartmentResultDto, RecoveryOperationError>.Success(
            new ReturnCompartmentResultDto(compartment.LockerCode, compartment.Number, compartment.Status));
    }

    private static RecoveryOperationError ValidateStorageInput(ResolveStorageInputDto input)
    {
        var operatorError = ValidateOperatorInput(input.OperatorName, input.Note);

        if (operatorError != RecoveryOperationError.None)
        {
            return operatorError;
        }

        if (!Enum.IsDefined(input.Resolution))
        {
            return RecoveryOperationError.InvalidResolution;
        }

        if (input.Resolution == StorageResolution.CompartmentFaulty && string.IsNullOrWhiteSpace(input.Note))
        {
            return RecoveryOperationError.OutOfServiceReasonRequired;
        }

        return RecoveryOperationError.None;
    }

    private static RecoveryOperationError ValidatePickupInput(ResolvePickupInputDto input)
    {
        var operatorError = ValidateOperatorInput(input.OperatorName, input.Note);

        if (operatorError != RecoveryOperationError.None)
        {
            return operatorError;
        }

        return Enum.IsDefined(input.Resolution)
            ? RecoveryOperationError.None
            : RecoveryOperationError.InvalidResolution;
    }

    private static RecoveryOperationError ValidateOperatorInput(string operatorName, string? note)
    {
        if (string.IsNullOrWhiteSpace(operatorName))
        {
            return RecoveryOperationError.OperatorNameRequired;
        }

        if (operatorName.Trim().Length > MaxOperatorNameLength)
        {
            return RecoveryOperationError.OperatorNameTooLong;
        }

        if (note?.Trim().Length > MaxNoteLength)
        {
            return RecoveryOperationError.NoteTooLong;
        }

        return RecoveryOperationError.None;
    }

    private static void ConfirmStorage(Parcel parcel, Compartment compartment, DateTimeOffset now)
    {
        parcel.Status = ParcelStatus.Stored;
        parcel.LockerCode = compartment.LockerCode;
        parcel.CompartmentNumber = compartment.Number;
        parcel.StoredAt = now;
        compartment.Status = CompartmentStatus.Occupied;
    }

    private static void RevertStorage(Parcel parcel, Compartment compartment, StorageResolution resolution, string? note, DateTimeOffset now)
    {
        parcel.Status = ParcelStatus.Registered;

        if (compartment.Id == Guid.Empty)
        {
            return;
        }

        compartment.ParcelId = null;

        if (resolution == StorageResolution.CompartmentFaulty)
        {
            compartment.Status = CompartmentStatus.OutOfService;
            compartment.OutOfServiceReason = note;
            compartment.OutOfServiceSince = now;
            return;
        }

        compartment.Status = CompartmentStatus.Available;
    }

    private async Task ConfirmPickupAsync(Parcel parcel, Compartment compartment, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var access = await _pickupAccesses.GetByParcelIdAsync(parcel.Id, cancellationToken);

        if (access.Id != Guid.Empty)
        {
            _pickupAccess.MarkUsed(access, now);
        }

        parcel.Status = ParcelStatus.PickedUp;
        parcel.PickedUpAt = now;
        compartment.Status = CompartmentStatus.Available;
        compartment.ParcelId = null;
    }

    private static RecoveryDecision ToDecision(StorageResolution resolution)
    {
        return resolution switch
        {
            StorageResolution.ParcelInside => RecoveryDecision.StorageConfirmed,
            StorageResolution.CompartmentFaulty => RecoveryDecision.StorageRevertedCompartmentOutOfService,
            _ => RecoveryDecision.StorageReverted
        };
    }

    private static RecoveryDecision ToDecision(PickupResolution resolution)
    {
        return resolution == PickupResolution.ParcelPickedUp
            ? RecoveryDecision.PickupConfirmed
            : RecoveryDecision.PickupReverted;
    }

    private static RecoveryRecord CreateRecord(Parcel parcel, Compartment compartment, RecoveryDecision decision, string operatorName, string? note, DateTimeOffset now)
    {
        return new RecoveryRecord
        {
            Id = Guid.NewGuid(),
            ParcelId = parcel.Id,
            TrackingCode = parcel.TrackingCode,
            CompartmentId = compartment.Id,
            LockerCode = compartment.LockerCode,
            CompartmentNumber = compartment.Number,
            Decision = decision,
            OperatorName = operatorName,
            Note = note,
            RecordedAt = now
        };
    }

    private static RecoveryRecord CreateCompartmentRecord(Compartment compartment, RecoveryDecision decision, string operatorName, string? note, DateTimeOffset now)
    {
        return new RecoveryRecord
        {
            Id = Guid.NewGuid(),
            ParcelId = null,
            TrackingCode = null,
            CompartmentId = compartment.Id,
            LockerCode = compartment.LockerCode,
            CompartmentNumber = compartment.Number,
            Decision = decision,
            OperatorName = operatorName,
            Note = note,
            RecordedAt = now
        };
    }

    private static Result<ResolveStorageResultDto, RecoveryOperationError> StorageFailure(RecoveryOperationError error)
    {
        return Result<ResolveStorageResultDto, RecoveryOperationError>.Failure(error);
    }

    private static Result<ResolvePickupResultDto, RecoveryOperationError> PickupFailure(RecoveryOperationError error)
    {
        return Result<ResolvePickupResultDto, RecoveryOperationError>.Failure(error);
    }

    private static Result<ReturnCompartmentResultDto, RecoveryOperationError> ReturnFailure(RecoveryOperationError error)
    {
        return Result<ReturnCompartmentResultDto, RecoveryOperationError>.Failure(error);
    }
}
