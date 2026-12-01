using HomeHunt.Data;
using HomeHunt.Data.Repositories;
using HomeHunt.Data.Repositories.Contracts;
using HomeHunt.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace HomeHunt.Tests.Repositories
{
    public class UnitOfWorkTests
    {
        [Fact]
        public async Task SaveChanges_ReturnsCount()
        {
            ApplicationDbContext context = TestDb.Create();
            UnitOfWork unitOfWork = new UnitOfWork(context);
            context.Locations.Add(new HomeHunt.Data.Models.Location { City = "Plovdiv", Neighborhood = "Kapana", PostalCode = "4000" });

            int changes = await unitOfWork.SaveChangesAsync();

            Assert.Equal(1, changes);
            Assert.Equal(1, await context.Locations.CountAsync());
        }

        [Theory]
        [InlineData(2601)]
        [InlineData(2627)]
        public async Task SaveChanges_DuplicateErrors(int sqlErrorNumber)
        {
            UnitOfWork unitOfWork = new UnitOfWork(new FailingContext(new DbUpdateException("Could not save changes", SqlExceptions.WithNumber(sqlErrorNumber))));

            DataUpdateException exception = await Assert.ThrowsAsync<DataUpdateException>(() => unitOfWork.SaveChangesAsync());

            Assert.True(exception.IsDuplicate);
        }

        [Fact]
        public async Task SaveChanges_NestedSqlError()
        {
            Exception nested = new InvalidOperationException("Wrapper failure", SqlExceptions.WithNumber(2601));
            UnitOfWork unitOfWork = new UnitOfWork(new FailingContext(new DbUpdateException("Could not save changes", nested)));

            DataUpdateException exception = await Assert.ThrowsAsync<DataUpdateException>(() => unitOfWork.SaveChangesAsync());

            Assert.True(exception.IsDuplicate);
        }

        [Fact]
        public async Task SaveChanges_OtherErrors()
        {
            UnitOfWork unitOfWork = new UnitOfWork(new FailingContext(new DbUpdateException("Could not save changes", SqlExceptions.WithNumber(547))));

            DataUpdateException exception = await Assert.ThrowsAsync<DataUpdateException>(() => unitOfWork.SaveChangesAsync());

            Assert.False(exception.IsDuplicate);
            Assert.NotNull(exception.InnerException);
        }

        [Fact]
        public async Task SaveChanges_NoSqlError()
        {
            UnitOfWork unitOfWork = new UnitOfWork(new FailingContext(new DbUpdateException("Could not save changes", new InvalidOperationException("Connection was reset"))));

            DataUpdateException exception = await Assert.ThrowsAsync<DataUpdateException>(() => unitOfWork.SaveChangesAsync());

            Assert.False(exception.IsDuplicate);
        }

        [Fact]
        public async Task Transaction_CommitAndDispose()
        {
            ApplicationDbContext context = TestDb.Create();
            UnitOfWork unitOfWork = new UnitOfWork(context);

            await using IUnitOfWorkTransaction transaction = await unitOfWork.BeginTransactionAsync();
            context.Locations.Add(new HomeHunt.Data.Models.Location { City = "Plovdiv", Neighborhood = "Kapana", PostalCode = "4000" });
            await unitOfWork.SaveChangesAsync();
            await transaction.CommitAsync();

            Assert.Equal(1, await context.Locations.CountAsync());
        }

        [Fact]
        public void DataUpdateException_KeepsInner()
        {
            Exception inner = new InvalidOperationException("Connection timed out");

            DataUpdateException exception = new DataUpdateException("Update failed", inner) { IsDuplicate = true };

            Assert.Equal("Update failed", exception.Message);
            Assert.Same(inner, exception.InnerException);
            Assert.True(exception.IsDuplicate);
        }

        private sealed class FailingContext : ApplicationDbContext
        {
            private readonly DbUpdateException _exception;

            public FailingContext(DbUpdateException exception)
                : base(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options)
            {
                _exception = exception;
            }

            public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            {
                throw _exception;
            }
        }
    }
}
