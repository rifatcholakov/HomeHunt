namespace HomeHunt.Data.Repositories.Contracts
{
    /// <summary>The operations every repository shares. Nothing is written until the unit of work saves.</summary>
    public interface IRepository<TEntity>
        where TEntity : class
    {
        Task<int> CountAsync(CancellationToken cancellationToken = default);

        void Add(TEntity entity);

        void Remove(TEntity entity);

        void Remove(IEnumerable<TEntity> entities);
    }
}
