using ParcelBox.Web.Common.Results;
using ParcelBox.Web.Contracts;
using ParcelBox.Web.Enums;

namespace ParcelBox.Web.Interfaces;

public interface IParcelBoxApiClient : IServiceHealthClient
{
    Task<ClientResult<ParcelDetailsDto>> RegisterAsync(RegisterParcelRequestDto request, CancellationToken cancellationToken = default);

    Task<ClientResult<ParcelDetailsDto>> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ClientResult<StoreParcelResultDto>> StoreAsync(Guid parcelId, CompartmentSelectionStrategy strategy, CancellationToken cancellationToken = default);

    Task<ClientResult<List<CompartmentDetailsDto>>> ListCompartmentsAsync(CancellationToken cancellationToken = default);

    Task<ClientResult<List<PendingOperationDto>>> ListPendingOperationsAsync(CancellationToken cancellationToken = default);

    Task<ClientResult<List<RecoveryRecordDto>>> ListRecoveryHistoryAsync(CancellationToken cancellationToken = default);

    Task<ClientResult<ResolveStorageResultDto>> ResolveStorageAsync(Guid parcelId, ResolveStorageRequestDto request, CancellationToken cancellationToken = default);

    Task<ClientResult<ResolvePickupResultDto>> ResolvePickupAsync(Guid parcelId, ResolvePickupRequestDto request, CancellationToken cancellationToken = default);

    Task<ClientResult<ReturnCompartmentResultDto>> ReturnCompartmentToServiceAsync(Guid compartmentId, ReturnCompartmentRequestDto request, CancellationToken cancellationToken = default);

    Task<ClientResult> PickupAsync(string trackingCode, string pickupCode, CancellationToken cancellationToken = default);

    Task<ClientResult<PickupCodeReissueResultDto>> ReissuePickupCodeAsync(string trackingCode, CancellationToken cancellationToken = default);
}
