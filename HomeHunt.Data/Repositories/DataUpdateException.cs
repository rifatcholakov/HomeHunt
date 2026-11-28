namespace HomeHunt.Data.Repositories
{
    /// <summary>Thrown when the database rejects a save, so callers do not have to know about EF Core exceptions.</summary>
    public class DataUpdateException : Exception
    {
        public DataUpdateException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        /// <summary>A unique index or primary key rejected the change.</summary>
        public bool IsDuplicate { get; init; }
    }
}
