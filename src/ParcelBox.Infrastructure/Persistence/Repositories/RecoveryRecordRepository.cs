using Microsoft.EntityFrameworkCore;
using ParcelBox.Application.Interfaces.Repositories;
using ParcelBox.Domain.Recovery.Models;

namespace ParcelBox.Infrastructure.Persistence.Repositories;

internal sealed class RecoveryRecordRepository : IRecoveryRecordRepository
{
    private readonly ParcelBoxDbContext _db;

    public RecoveryRecordRepository(ParcelBoxDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(RecoveryRecord record, CancellationToken cancellationToken)
    {
        await _db.RecoveryRecords.AddAsync(record, cancellationToken);
    }

    public async Task<IReadOnlyList<RecoveryRecord>> GetRecentAsync(int count, CancellationToken cancellationToken)
    {
        return await _db.RecoveryRecords
            .AsNoTracking()
            .OrderByDescending(record => record.RecordedAt)
            .Take(count)
            .ToListAsync(cancellationToken);
    }
}
