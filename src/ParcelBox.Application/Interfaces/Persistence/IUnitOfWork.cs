namespace ParcelBox.Application.Interfaces.Persistence;

public interface IUnitOfWork
{
    Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken);

    Task<bool> TryExecuteInTransactionAsync(Func<CancellationToken, Task<bool>> work, CancellationToken cancellationToken);
}
