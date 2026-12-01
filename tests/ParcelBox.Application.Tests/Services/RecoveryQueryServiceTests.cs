using ParcelBox.Application.Enums;
using ParcelBox.Application.Services;
using ParcelBox.Application.Tests.TestDoubles;
using ParcelBox.Domain.Common.Enums;
using ParcelBox.Domain.Lockers.Enums;
using ParcelBox.Domain.Lockers.Models;
using ParcelBox.Domain.Parcels.Enums;
using ParcelBox.Domain.Parcels.Models;

namespace ParcelBox.Application.Tests.Services;

public sealed class RecoveryQueryServiceTests
{
    private readonly ParcelRepositoryFake _parcels = new();
    private readonly CompartmentRepositoryFake _compartments = new();

    [Fact]
    public async Task GetPendingOperationsAsync_ReturnsOnlyPendingParcelsWithTheirCompartments()
    {
        var storagePending = AddParcel("PKG-001", ParcelStatus.StoragePending);
        var pickupPending = AddParcel("PKG-002", ParcelStatus.PickupPending);
        AddParcel("PKG-003", ParcelStatus.Stored);
        AddParcel("PKG-004", ParcelStatus.Registered);
        AddCompartment("A1", CompartmentStatus.Reserved, storagePending.Id);
        AddCompartment("A2", CompartmentStatus.Occupied, pickupPending.Id);

        var result = await CreateService().GetPendingOperationsAsync(CancellationToken.None);

        Assert.Collection(
            result,
            storage =>
            {
                Assert.Equal("PKG-001", storage.TrackingCode);
                Assert.Equal(PendingOperationType.Storage, storage.OperationType);
                Assert.Equal("A1", storage.CompartmentNumber);
            },
            pickup =>
            {
                Assert.Equal("PKG-002", pickup.TrackingCode);
                Assert.Equal(PendingOperationType.Pickup, pickup.OperationType);
                Assert.Equal("A2", pickup.CompartmentNumber);
            });
    }

    [Fact]
    public async Task GetPendingOperationsAsync_WhenNoCompartmentIsLinked_ReturnsOperationWithoutCompartment()
    {
        AddParcel("PKG-001", ParcelStatus.StoragePending);

        var result = await CreateService().GetPendingOperationsAsync(CancellationToken.None);

        var operation = Assert.Single(result);
        Assert.Null(operation.CompartmentId);
        Assert.Null(operation.CompartmentNumber);
    }

    [Fact]
    public async Task GetPendingOperationsAsync_WhenNothingIsPending_ReturnsEmptyList()
    {
        AddParcel("PKG-001", ParcelStatus.Stored);

        var result = await CreateService().GetPendingOperationsAsync(CancellationToken.None);

        Assert.Empty(result);
    }

    private RecoveryQueryService CreateService()
    {
        return new RecoveryQueryService(_parcels, _compartments);
    }

    private Parcel AddParcel(string trackingCode, ParcelStatus status)
    {
        var parcel = new Parcel
        {
            Id = Guid.NewGuid(),
            TrackingCode = trackingCode,
            RecipientPhone = "+38160111222",
            Size = SizeCategory.Small,
            Status = status
        };

        _parcels.Items.Add(parcel);
        return parcel;
    }

    private void AddCompartment(string number, CompartmentStatus status, Guid parcelId)
    {
        _compartments.Items.Add(new Compartment
        {
            Id = Guid.NewGuid(),
            LockerCode = "PB-01",
            Number = number,
            Size = SizeCategory.Small,
            Status = status,
            ParcelId = parcelId
        });
    }
}
