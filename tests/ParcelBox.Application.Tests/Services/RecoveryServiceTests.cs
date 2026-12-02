using ParcelBox.Application.DTOs.Recovery;
using ParcelBox.Application.Enums;
using ParcelBox.Application.Services;
using ParcelBox.Application.Tests.TestDoubles;
using ParcelBox.Domain.Common.Enums;
using ParcelBox.Domain.Lockers.Enums;
using ParcelBox.Domain.Lockers.Models;
using ParcelBox.Domain.Parcels.Enums;
using ParcelBox.Domain.Parcels.Models;
using ParcelBox.Domain.Pickup.Enums;
using ParcelBox.Domain.Pickup.Models;
using ParcelBox.Domain.Recovery.Enums;

namespace ParcelBox.Application.Tests.Services;

public sealed class RecoveryServiceTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-01-01T10:00:00+00:00");

    private readonly ParcelRepositoryFake _parcels = new();
    private readonly CompartmentRepositoryFake _compartments = new();
    private readonly RecoveryRecordRepositoryFake _recoveryRecords = new();
    private readonly PickupAccessRepositoryFake _pickupAccesses = new();
    private readonly MessageGatewayFake _messageGateway = new();
    private readonly UnitOfWorkFake _unitOfWork = new();

    [Fact]
    public async Task ResolveStorageAsync_ParcelInside_StoresParcelAndSendsPickupCode()
    {
        var parcel = AddParcel(ParcelStatus.StoragePending);
        var compartment = AddCompartment(parcel.Id, CompartmentStatus.Reserved);

        var result = await CreateService().ResolveStorageAsync(StorageInput(parcel.Id, StorageResolution.ParcelInside), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ParcelStatus.Stored, parcel.Status);
        Assert.Equal("PB-01", parcel.LockerCode);
        Assert.Equal("A1", parcel.CompartmentNumber);
        Assert.Equal(Now, parcel.StoredAt);
        Assert.Equal(CompartmentStatus.Occupied, compartment.Status);
        Assert.Equal(parcel.Id, compartment.ParcelId);
        Assert.Equal(PickupStatus.Active, Assert.Single(_pickupAccesses.Items).Status);
        Assert.Equal(PickupMessageStatus.Delivered, result.Value.MessageDelivery);
        Assert.Contains("123456", _messageGateway.LastMessage?.Text);

        var record = Assert.Single(_recoveryRecords.Items);
        Assert.Equal(RecoveryDecision.StorageConfirmed, record.Decision);
        Assert.Equal("Jelena", record.OperatorName);
        Assert.Equal("A1", record.CompartmentNumber);
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task ResolveStorageAsync_ParcelInside_KeepsDecision_WhenMessageGatewayIsUnavailable()
    {
        var parcel = AddParcel(ParcelStatus.StoragePending);
        AddCompartment(parcel.Id, CompartmentStatus.Reserved);
        _messageGateway.Error = MessageGatewayError.Unavailable;

        var result = await CreateService().ResolveStorageAsync(StorageInput(parcel.Id, StorageResolution.ParcelInside), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ParcelStatus.Stored, parcel.Status);
        Assert.Equal(PickupMessageStatus.Failed, result.Value.MessageDelivery);
    }

    [Fact]
    public async Task ResolveStorageAsync_CompartmentEmpty_ReturnsParcelToCourierAndReleasesCompartment()
    {
        var parcel = AddParcel(ParcelStatus.StoragePending);
        var compartment = AddCompartment(parcel.Id, CompartmentStatus.Reserved);

        var result = await CreateService().ResolveStorageAsync(StorageInput(parcel.Id, StorageResolution.CompartmentEmpty), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ParcelStatus.Registered, parcel.Status);
        Assert.Equal(CompartmentStatus.Available, compartment.Status);
        Assert.Null(compartment.ParcelId);
        Assert.Empty(_pickupAccesses.Items);
        Assert.Null(_messageGateway.LastMessage);
        Assert.Null(result.Value.MessageDelivery);
        Assert.Equal(RecoveryDecision.StorageReverted, Assert.Single(_recoveryRecords.Items).Decision);
    }

    [Fact]
    public async Task ResolveStorageAsync_CompartmentFaulty_TakesCompartmentOutOfService()
    {
        var parcel = AddParcel(ParcelStatus.StoragePending);
        var compartment = AddCompartment(parcel.Id, CompartmentStatus.Reserved);

        var result = await CreateService().ResolveStorageAsync(StorageInput(parcel.Id, StorageResolution.CompartmentFaulty, "Lock does not close"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ParcelStatus.Registered, parcel.Status);
        Assert.Equal(CompartmentStatus.OutOfService, compartment.Status);
        Assert.Null(compartment.ParcelId);
        Assert.Equal("Lock does not close", compartment.OutOfServiceReason);
        Assert.Equal(Now, compartment.OutOfServiceSince);
        Assert.Equal(RecoveryDecision.StorageRevertedCompartmentOutOfService, Assert.Single(_recoveryRecords.Items).Decision);
    }

    [Fact]
    public async Task ResolveStorageAsync_CompartmentFaulty_RequiresReason()
    {
        var parcel = AddParcel(ParcelStatus.StoragePending);
        var compartment = AddCompartment(parcel.Id, CompartmentStatus.Reserved);

        var result = await CreateService().ResolveStorageAsync(StorageInput(parcel.Id, StorageResolution.CompartmentFaulty), CancellationToken.None);

        Assert.Equal(RecoveryOperationError.OutOfServiceReasonRequired, result.Error);
        Assert.Equal(ParcelStatus.StoragePending, parcel.Status);
        Assert.Equal(CompartmentStatus.Reserved, compartment.Status);
        Assert.Empty(_recoveryRecords.Items);
    }

    [Fact]
    public async Task ResolveStorageAsync_RequiresOperatorName()
    {
        var parcel = AddParcel(ParcelStatus.StoragePending);
        AddCompartment(parcel.Id, CompartmentStatus.Reserved);
        var input = new ResolveStorageInputDto(parcel.Id, StorageResolution.CompartmentEmpty, "  ", null);

        var result = await CreateService().ResolveStorageAsync(input, CancellationToken.None);

        Assert.Equal(RecoveryOperationError.OperatorNameRequired, result.Error);
        Assert.Equal(ParcelStatus.StoragePending, parcel.Status);
    }

    [Fact]
    public async Task ResolveStorageAsync_RejectsSecondDecisionForSameParcel()
    {
        var parcel = AddParcel(ParcelStatus.StoragePending);
        AddCompartment(parcel.Id, CompartmentStatus.Reserved);
        var service = CreateService();

        var first = await service.ResolveStorageAsync(StorageInput(parcel.Id, StorageResolution.CompartmentEmpty), CancellationToken.None);
        var second = await service.ResolveStorageAsync(StorageInput(parcel.Id, StorageResolution.ParcelInside), CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.Equal(RecoveryOperationError.OperationNotPending, second.Error);
        Assert.Single(_recoveryRecords.Items);
    }

    [Fact]
    public async Task ResolveStorageAsync_ParcelInside_RequiresLinkedCompartment()
    {
        var parcel = AddParcel(ParcelStatus.StoragePending);

        var result = await CreateService().ResolveStorageAsync(StorageInput(parcel.Id, StorageResolution.ParcelInside), CancellationToken.None);

        Assert.Equal(RecoveryOperationError.CompartmentNotLinked, result.Error);
        Assert.Equal(ParcelStatus.StoragePending, parcel.Status);
    }

    [Fact]
    public async Task ResolveStorageAsync_CompartmentEmpty_WithoutLinkedCompartment_ReturnsParcelToCourier()
    {
        var parcel = AddParcel(ParcelStatus.StoragePending);

        var result = await CreateService().ResolveStorageAsync(StorageInput(parcel.Id, StorageResolution.CompartmentEmpty), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ParcelStatus.Registered, parcel.Status);
        Assert.Null(result.Value.CompartmentStatus);
    }

    [Fact]
    public async Task ResolveStorageAsync_ReturnsPersistenceError_AndSendsNoMessage_WhenSaveFails()
    {
        var parcel = AddParcel(ParcelStatus.StoragePending);
        AddCompartment(parcel.Id, CompartmentStatus.Reserved);
        _unitOfWork.CanSave = false;

        var result = await CreateService().ResolveStorageAsync(StorageInput(parcel.Id, StorageResolution.ParcelInside), CancellationToken.None);

        Assert.Equal(RecoveryOperationError.PersistenceUnavailable, result.Error);
        Assert.Null(_messageGateway.LastMessage);
    }

    [Fact]
    public async Task ResolvePickupAsync_ParcelPickedUp_CompletesPickupAndReleasesCompartment()
    {
        var parcel = AddParcel(ParcelStatus.PickupPending);
        var compartment = AddCompartment(parcel.Id, CompartmentStatus.Occupied);
        var access = AddPickupAccess(parcel.Id);

        var result = await CreateService().ResolvePickupAsync(PickupInput(parcel.Id, PickupResolution.ParcelPickedUp), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ParcelStatus.PickedUp, parcel.Status);
        Assert.Equal(Now, parcel.PickedUpAt);
        Assert.Equal(CompartmentStatus.Available, compartment.Status);
        Assert.Null(compartment.ParcelId);
        Assert.Equal(PickupStatus.Used, access.Status);
        Assert.Equal(Now, access.UsedAt);
        Assert.Null(_messageGateway.LastMessage);
        Assert.Equal(RecoveryDecision.PickupConfirmed, Assert.Single(_recoveryRecords.Items).Decision);
    }

    [Fact]
    public async Task ResolvePickupAsync_ParcelStillInside_ReturnsParcelToStoredAndKeepsPickupCode()
    {
        var parcel = AddParcel(ParcelStatus.PickupPending);
        var compartment = AddCompartment(parcel.Id, CompartmentStatus.Occupied);
        var access = AddPickupAccess(parcel.Id);

        var result = await CreateService().ResolvePickupAsync(PickupInput(parcel.Id, PickupResolution.ParcelStillInside), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ParcelStatus.Stored, parcel.Status);
        Assert.Null(parcel.PickedUpAt);
        Assert.Equal(CompartmentStatus.Occupied, compartment.Status);
        Assert.Equal(parcel.Id, compartment.ParcelId);
        Assert.Equal(PickupStatus.Active, access.Status);
        Assert.Equal(RecoveryDecision.PickupReverted, Assert.Single(_recoveryRecords.Items).Decision);
    }

    [Fact]
    public async Task ResolvePickupAsync_RejectsParcelThatIsNotWaitingForPickupReview()
    {
        var parcel = AddParcel(ParcelStatus.Stored);
        AddCompartment(parcel.Id, CompartmentStatus.Occupied);

        var result = await CreateService().ResolvePickupAsync(PickupInput(parcel.Id, PickupResolution.ParcelPickedUp), CancellationToken.None);

        Assert.Equal(RecoveryOperationError.OperationNotPending, result.Error);
        Assert.Equal(ParcelStatus.Stored, parcel.Status);
        Assert.Empty(_recoveryRecords.Items);
    }

    [Fact]
    public async Task ResolvePickupAsync_RequiresOccupiedCompartment()
    {
        var parcel = AddParcel(ParcelStatus.PickupPending);
        AddCompartment(parcel.Id, CompartmentStatus.Reserved);

        var result = await CreateService().ResolvePickupAsync(PickupInput(parcel.Id, PickupResolution.ParcelPickedUp), CancellationToken.None);

        Assert.Equal(RecoveryOperationError.CompartmentNotOccupied, result.Error);
        Assert.Equal(ParcelStatus.PickupPending, parcel.Status);
    }

    [Fact]
    public async Task ResolvePickupAsync_RejectsSecondDecisionForSameParcel()
    {
        var parcel = AddParcel(ParcelStatus.PickupPending);
        AddCompartment(parcel.Id, CompartmentStatus.Occupied);
        AddPickupAccess(parcel.Id);
        var service = CreateService();

        var first = await service.ResolvePickupAsync(PickupInput(parcel.Id, PickupResolution.ParcelPickedUp), CancellationToken.None);
        var second = await service.ResolvePickupAsync(PickupInput(parcel.Id, PickupResolution.ParcelStillInside), CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.Equal(RecoveryOperationError.OperationNotPending, second.Error);
        Assert.Single(_recoveryRecords.Items);
    }

    [Fact]
    public async Task ResolvePickupAsync_RequiresOperatorName()
    {
        var parcel = AddParcel(ParcelStatus.PickupPending);
        AddCompartment(parcel.Id, CompartmentStatus.Occupied);
        var input = new ResolvePickupInputDto(parcel.Id, PickupResolution.ParcelPickedUp, "", null);

        var result = await CreateService().ResolvePickupAsync(input, CancellationToken.None);

        Assert.Equal(RecoveryOperationError.OperatorNameRequired, result.Error);
        Assert.Equal(ParcelStatus.PickupPending, parcel.Status);
    }

    private RecoveryService CreateService()
    {
        var pickupAccess = new PickupAccessService(_pickupAccesses, new PickupCodeServiceFake());
        var notifications = new NotificationService(_messageGateway);

        return new RecoveryService(_parcels, _compartments, _recoveryRecords, _pickupAccesses, pickupAccess, notifications, _unitOfWork, new FixedTimeProvider(Now));
    }

    private static ResolveStorageInputDto StorageInput(Guid parcelId, StorageResolution resolution, string? note = null)
    {
        return new ResolveStorageInputDto(parcelId, resolution, "Jelena", note);
    }

    private static ResolvePickupInputDto PickupInput(Guid parcelId, PickupResolution resolution)
    {
        return new ResolvePickupInputDto(parcelId, resolution, "Jelena", null);
    }

    private PickupAccess AddPickupAccess(Guid parcelId)
    {
        var access = new PickupAccess
        {
            Id = Guid.NewGuid(),
            ParcelId = parcelId,
            CodeHash = "hash:123456",
            ExpiresAt = Now.AddHours(24),
            Status = PickupStatus.Active
        };

        _pickupAccesses.Items.Add(access);
        return access;
    }

    private Parcel AddParcel(ParcelStatus status)
    {
        var parcel = new Parcel
        {
            Id = Guid.NewGuid(),
            TrackingCode = "PKG-001",
            RecipientPhone = "+38160111222",
            Size = SizeCategory.Small,
            Status = status
        };

        _parcels.Items.Add(parcel);
        return parcel;
    }

    private Compartment AddCompartment(Guid parcelId, CompartmentStatus status)
    {
        var compartment = new Compartment
        {
            Id = Guid.NewGuid(),
            LockerCode = "PB-01",
            Number = "A1",
            Size = SizeCategory.Small,
            Status = status,
            ParcelId = parcelId
        };

        _compartments.Items.Add(compartment);
        return compartment;
    }
}
