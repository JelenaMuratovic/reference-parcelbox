using ParcelBox.Application.Enums;
using ParcelBox.Application.Services;
using ParcelBox.Application.Tests.TestDoubles;
using ParcelBox.Domain.Common.Enums;
using ParcelBox.Domain.Lockers.Enums;
using ParcelBox.Domain.Lockers.Models;
using ParcelBox.Domain.Parcels.Enums;
using ParcelBox.Domain.Parcels.Models;
using ParcelBox.Domain.Recovery.Enums;
using ParcelBox.Domain.Recovery.Models;

namespace ParcelBox.Application.Tests.Services;

public sealed class RecoveryQueryServiceTests
{
    private readonly ParcelRepositoryFake _parcels = new();
    private readonly CompartmentRepositoryFake _compartments = new();
    private readonly RecoveryRecordRepositoryFake _recoveryRecords = new();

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

    [Fact]
    public async Task GetHistoryAsync_ReturnsNewestDecisionsFirst()
    {
        var start = DateTimeOffset.Parse("2026-01-01T10:00:00+00:00");
        AddRecord(RecoveryDecision.StorageConfirmed, "PKG-001", start);
        AddRecord(RecoveryDecision.CompartmentReturnedToService, null, start.AddMinutes(10));

        var result = await CreateService().GetHistoryAsync(CancellationToken.None);

        Assert.Collection(
            result,
            newest =>
            {
                Assert.Equal(RecoveryDecision.CompartmentReturnedToService, newest.Decision);
                Assert.Null(newest.TrackingCode);
            },
            oldest =>
            {
                Assert.Equal(RecoveryDecision.StorageConfirmed, oldest.Decision);
                Assert.Equal("PKG-001", oldest.TrackingCode);
                Assert.Equal("Jelena", oldest.OperatorName);
                Assert.Equal("A1", oldest.CompartmentNumber);
            });
    }

    [Fact]
    public async Task GetHistoryAsync_ReturnsAtMostTwentyDecisions()
    {
        var start = DateTimeOffset.Parse("2026-01-01T10:00:00+00:00");

        for (var index = 0; index < 25; index++)
        {
            AddRecord(RecoveryDecision.StorageReverted, $"PKG-{index:000}", start.AddMinutes(index));
        }

        var result = await CreateService().GetHistoryAsync(CancellationToken.None);

        Assert.Equal(20, result.Count);
        Assert.Equal("PKG-024", result[0].TrackingCode);
    }

    private RecoveryQueryService CreateService()
    {
        return new RecoveryQueryService(_parcels, _compartments, _recoveryRecords);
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

    private void AddRecord(RecoveryDecision decision, string? trackingCode, DateTimeOffset recordedAt)
    {
        _recoveryRecords.Items.Add(new RecoveryRecord
        {
            Id = Guid.NewGuid(),
            TrackingCode = trackingCode,
            LockerCode = "PB-01",
            CompartmentNumber = "A1",
            Decision = decision,
            OperatorName = "Jelena",
            RecordedAt = recordedAt
        });
    }
}
