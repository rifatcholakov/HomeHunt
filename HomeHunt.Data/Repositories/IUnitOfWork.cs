namespace HomeHunt.Data.Repositories
{
    public interface IUnitOfWork
    {
        /// <exception cref="DataUpdateException">The database rejected the changes.</exception>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    }
}
