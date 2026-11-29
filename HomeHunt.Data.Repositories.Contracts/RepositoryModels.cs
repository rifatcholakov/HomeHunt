using HomeHunt.Common;
using HomeHunt.Common.Enums;

namespace HomeHunt.Data.Repositories.Contracts
{
    /// <summary>What to look for when searching properties, including the sort order and the page to return.</summary>
    public class PropertySearchCriteria
    {
        public string? City { get; set; }

        public PropertyType? PropertyType { get; set; }

        public ListingType? ListingType { get; set; }

        public decimal? MinPrice { get; set; }

        public decimal? MaxPrice { get; set; }

        public int? MinBedrooms { get; set; }

        public decimal? MinArea { get; set; }

        public string SortBy { get; set; } = SortOptions.Newest;

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = DisplayConstants.PropertiesPageSize;
    }

    public class PropertyStatusCount
    {
        public PropertyStatus Status { get; set; }

        public int Count { get; set; }
    }

    public class CityPropertyCount
    {
        public string City { get; set; } = string.Empty;

        public int PropertyCount { get; set; }
    }

    /// <summary>A user together with the agent profile and property count that belong to the account.</summary>
    public class UserSummary
    {
        public string Id { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public int? AgentId { get; set; }

        public int PropertyCount { get; set; }
    }
}
