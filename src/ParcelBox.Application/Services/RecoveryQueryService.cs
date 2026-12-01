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
    private static readonly ParcelStatus[] PendingStatuses = [ParcelStatus.StoragePending, ParcelStatus.PickupPending];

    private readonly IParcelRepository _parcels;
    private readonly ICompartmentRepository _compartments;

    public RecoveryQueryService(IParcelRepository parcels, ICompartmentRepository compartments)
    {
        _parcels = parcels;
        _compartments = compartments;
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
