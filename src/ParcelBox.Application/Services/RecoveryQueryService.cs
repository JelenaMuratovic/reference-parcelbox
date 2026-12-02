using ParcelBox.Application.DTOs.Recovery;
using ParcelBox.Application.Enums;
using ParcelBox.Application.Interfaces.Repositories;
using ParcelBox.Application.Interfaces.Services;
using ParcelBox.Domain.Lockers.Models;
using ParcelBox.Domain.Parcels.Enums;
using ParcelBox.Domain.Parcels.Models;

namespace ParcelBox.Application.Services;

public sealed class RecoveryQueryService : IRecoveryQueryService
{
    private const int HistoryLimit = 20;
    private static readonly ParcelStatus[] PendingStatuses = [ParcelStatus.StoragePending, ParcelStatus.PickupPending];

    private readonly IParcelRepository _parcels;
    private readonly ICompartmentRepository _compartments;
    private readonly IRecoveryRecordRepository _recoveryRecords;

    public RecoveryQueryService(IParcelRepository parcels, ICompartmentRepository compartments, IRecoveryRecordRepository recoveryRecords)
    {
        _parcels = parcels;
        _compartments = compartments;
        _recoveryRecords = recoveryRecords;
    }

    public async Task<IReadOnlyList<PendingOperationDto>> GetPendingOperationsAsync(CancellationToken cancellationToken)
    {
        var parcels = await _parcels.GetByStatusesAsync(PendingStatuses, cancellationToken);

        if (parcels.Count == 0)
        {
            return [];
        }

        // A locker has few compartments, so one read is simpler than a query per parcel.
        var compartments = await _compartments.GetAllAsync(cancellationToken);

        return parcels
            .Select(parcel => ToPendingOperation(parcel, compartments.FirstOrDefault(compartment => compartment.ParcelId == parcel.Id)))
            .ToList();
    }

    public async Task<IReadOnlyList<RecoveryRecordDto>> GetHistoryAsync(CancellationToken cancellationToken)
    {
        var records = await _recoveryRecords.GetRecentAsync(HistoryLimit, cancellationToken);

        return records
            .Select(record => new RecoveryRecordDto(
                record.Id,
                record.TrackingCode,
                record.LockerCode,
                record.CompartmentNumber,
                record.Decision,
                record.OperatorName,
                record.Note,
                record.RecordedAt))
            .ToList();
    }

    private static PendingOperationDto ToPendingOperation(Parcel parcel, Compartment? compartment)
    {
        var operationType = parcel.Status == ParcelStatus.StoragePending
            ? PendingOperationType.Storage
            : PendingOperationType.Pickup;

        return new PendingOperationDto(
            parcel.Id,
            parcel.TrackingCode,
            parcel.Size,
            operationType,
            compartment?.Id,
            compartment?.LockerCode,
            compartment?.Number);
    }
}
