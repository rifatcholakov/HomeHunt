using HomeHunt.Data.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HomeHunt.Data.Repositories
{
    public class Repository<TEntity> : IRepository<TEntity>
        where TEntity : class
    {
        public Repository(ApplicationDbContext context)
        {
            Context = context;
            Set = context.Set<TEntity>();
        }

        protected ApplicationDbContext Context { get; }

        protected DbSet<TEntity> Set { get; }

        public Task<int> CountAsync(CancellationToken cancellationToken = default)
        {
            return Set.CountAsync(cancellationToken);
        }

        public void Add(TEntity entity)
        {
            Set.Add(entity);
        }

        public void Remove(TEntity entity)
        {
            Set.Remove(entity);
        }

        public void Remove(IEnumerable<TEntity> entities)
        {
            Set.RemoveRange(entities);
        }
    }
}
