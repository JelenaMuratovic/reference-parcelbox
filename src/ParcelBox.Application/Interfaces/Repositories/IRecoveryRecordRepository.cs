using ParcelBox.Domain.Recovery.Models;

namespace ParcelBox.Application.Interfaces.Repositories;

public interface IRecoveryRecordRepository
{
    Task AddAsync(RecoveryRecord record, CancellationToken cancellationToken);

    Task<IReadOnlyList<RecoveryRecord>> GetRecentAsync(int count, CancellationToken cancellationToken);
}
