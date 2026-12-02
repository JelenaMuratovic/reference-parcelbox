using ParcelBox.Application.Interfaces.Repositories;
using ParcelBox.Domain.Recovery.Models;

namespace ParcelBox.Application.Tests.TestDoubles;

internal sealed class RecoveryRecordRepositoryFake : IRecoveryRecordRepository
{
    public List<RecoveryRecord> Items { get; } = [];

    public Task AddAsync(RecoveryRecord record, CancellationToken cancellationToken)
    {
        Items.Add(record);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<RecoveryRecord>> GetRecentAsync(int count, CancellationToken cancellationToken)
    {
        IReadOnlyList<RecoveryRecord> result = Items
            .OrderByDescending(record => record.RecordedAt)
            .Take(count)
            .ToList();

        return Task.FromResult(result);
    }
}
