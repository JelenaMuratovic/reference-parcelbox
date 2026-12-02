using ParcelBox.Application.Common.Results;
using ParcelBox.Application.DTOs.Recovery;
using ParcelBox.Application.Enums;

namespace ParcelBox.Application.Interfaces.Services;

public interface IRecoveryService
{
    Task<Result<ResolveStorageResultDto, RecoveryOperationError>> ResolveStorageAsync(ResolveStorageInputDto input, CancellationToken cancellationToken);

    Task<Result<ResolvePickupResultDto, RecoveryOperationError>> ResolvePickupAsync(ResolvePickupInputDto input, CancellationToken cancellationToken);

    Task<Result<ReturnCompartmentResultDto, RecoveryOperationError>> ReturnCompartmentToServiceAsync(ReturnCompartmentInputDto input, CancellationToken cancellationToken);
}
