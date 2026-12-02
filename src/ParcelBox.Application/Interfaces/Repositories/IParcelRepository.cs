using ParcelBox.Application.Enums;
using ParcelBox.Domain.Parcels.Enums;
using ParcelBox.Domain.Parcels.Models;

namespace ParcelBox.Application.Interfaces.Repositories;

public interface IParcelRepository
{
    Task<bool> TrackingCodeExistsAsync(string trackingCode, CancellationToken cancellationToken);

    Task<Parcel> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Parcel> GetByTrackingCodeAsync(string trackingCode, CancellationToken cancellationToken);

    Task<IReadOnlyList<Parcel>> GetByStatusesAsync(IReadOnlyCollection<ParcelStatus> statuses, CancellationToken cancellationToken);

    Task<ClaimResult> TryBeginStorageAsync(Guid parcelId, CancellationToken cancellationToken);

    Task<ClaimResult> TryResetStorageAsync(Guid parcelId, CancellationToken cancellationToken);

    Task<ClaimResult> TryCompleteStorageAsync(Guid parcelId, CancellationToken cancellationToken);

    Task<ClaimResult> TryBeginPickupAsync(Guid parcelId, CancellationToken cancellationToken);

    Task<ClaimResult> TryResetPickupAsync(Guid parcelId, CancellationToken cancellationToken);

    Task<ClaimResult> TryCompletePickupAsync(Guid parcelId, CancellationToken cancellationToken);

    Task AddAsync(Parcel parcel, CancellationToken cancellationToken);
}
