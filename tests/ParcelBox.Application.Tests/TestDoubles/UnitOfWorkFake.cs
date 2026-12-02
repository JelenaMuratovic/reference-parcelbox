using ParcelBox.Application.Interfaces.Persistence;

namespace ParcelBox.Application.Tests.TestDoubles;

internal sealed class UnitOfWorkFake : IUnitOfWork
{
    public int SaveCalls { get; private set; }
    public bool CanSave { get; set; } = true;

    public Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCalls++;
        return Task.FromResult(CanSave);
    }

    public async Task<bool> TryExecuteInTransactionAsync(Func<CancellationToken, Task<bool>> work, CancellationToken cancellationToken)
    {
        if (!await work(cancellationToken))
        {
            return false;
        }

        return await TrySaveChangesAsync(cancellationToken);
    }
}
