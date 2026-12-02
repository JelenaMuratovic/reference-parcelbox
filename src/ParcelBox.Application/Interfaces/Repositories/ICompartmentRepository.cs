using ParcelBox.Application.Enums;
using ParcelBox.Domain.Lockers.Models;

namespace ParcelBox.Application.Interfaces.Repositories;

public interface ICompartmentRepository
{
    Task<IReadOnlyList<Compartment>> GetAvailableAsync(CancellationToken cancellationToken);

    Task<ClaimResult> TryReserveAsync(Guid compartmentId, Guid parcelId, CancellationToken cancellationToken);

    Task<Compartment> GetByParcelIdAsync(Guid parcelId, CancellationToken cancellationToken);

    Task<Compartment> GetByIdAsync(Guid compartmentId, CancellationToken cancellationToken);

    Task<ClaimResult> TryReturnToServiceAsync(Guid compartmentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Compartment>> GetAllAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Compartment>> GetAllForAssignmentAsync(CancellationToken cancellationToken);
}
