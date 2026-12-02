using ParcelBox.Application.DTOs.Recovery;

namespace ParcelBox.Application.Interfaces.Services;

public interface IRecoveryQueryService
{
    Task<IReadOnlyList<PendingOperationDto>> GetPendingOperationsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<RecoveryRecordDto>> GetHistoryAsync(CancellationToken cancellationToken);
}
