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
}
