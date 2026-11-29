using HomeHunt.Data.Repositories.Contracts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace HomeHunt.Data.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private const int UniqueIndexViolation = 2601;
        private const int PrimaryKeyViolation = 2627;

        private readonly ApplicationDbContext _context;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                throw new DataUpdateException(ex.Message, ex) { IsDuplicate = IsUniqueViolation(ex) };
            }
        }

        public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            return new UnitOfWorkTransaction(transaction);
        }

        private static bool IsUniqueViolation(Exception exception)
        {
            for (Exception? current = exception; current != null; current = current.InnerException)
            {
                if (current is SqlException { Number: UniqueIndexViolation or PrimaryKeyViolation })
                {
                    return true;
                }
            }

            return false;
        }

        private sealed class UnitOfWorkTransaction : IUnitOfWorkTransaction
        {
            private readonly IDbContextTransaction _transaction;

            public UnitOfWorkTransaction(IDbContextTransaction transaction)
            {
                _transaction = transaction;
            }

            public Task CommitAsync(CancellationToken cancellationToken = default)
            {
                return _transaction.CommitAsync(cancellationToken);
            }

            public ValueTask DisposeAsync()
            {
                return _transaction.DisposeAsync();
            }
        }
    }
}
