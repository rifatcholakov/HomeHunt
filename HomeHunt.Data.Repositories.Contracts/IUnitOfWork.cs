namespace HomeHunt.Data.Repositories.Contracts
{
    public interface IUnitOfWork
    {
        /// <exception cref="DataUpdateException">The database rejected the changes.</exception>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    }
}
