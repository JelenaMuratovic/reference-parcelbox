using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ParcelBox.Application.Interfaces.Persistence;
using ParcelBox.Domain.Lockers.Models;
using ParcelBox.Domain.Parcels.Models;
using ParcelBox.Domain.Pickup.Models;
using ParcelBox.Domain.Recovery.Models;

namespace ParcelBox.Infrastructure.Persistence;

public sealed class ParcelBoxDbContext : DbContext, IUnitOfWork
{
    public ParcelBoxDbContext(DbContextOptions<ParcelBoxDbContext> options)
        : base(options)
    {
    }

    public DbSet<Parcel> Parcels => Set<Parcel>();
    public DbSet<Compartment> Compartments => Set<Compartment>();
    public DbSet<PickupAccess> PickupAccesses => Set<PickupAccess>();
    public DbSet<RecoveryRecord> RecoveryRecords => Set<RecoveryRecord>();

    public async Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
        catch (SqliteException)
        {
            return false;
        }
    }

    public async Task<bool> TryExecuteInTransactionAsync(Func<CancellationToken, Task<bool>> work, CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await Database.BeginTransactionAsync(cancellationToken);

            if (!await work(cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                ChangeTracker.Clear();
                return false;
            }

            await SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            ChangeTracker.Clear();
            return false;
        }
        catch (SqliteException)
        {
            ChangeTracker.Clear();
            return false;
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ParcelBoxDbContext).Assembly);
    }
}
