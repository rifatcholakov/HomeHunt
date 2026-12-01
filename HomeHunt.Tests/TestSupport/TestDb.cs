using HomeHunt.Common.Enums;
using HomeHunt.Data;
using HomeHunt.Data.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace HomeHunt.Tests.TestSupport
{
    public static class TestDb
    {
        public static ApplicationDbContext Create()
        {
            DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            return new ApplicationDbContext(options);
        }

        public static Location AddLocation(this ApplicationDbContext context, string city = "Sofia", string neighborhood = "Center", string postalCode = "1000")
        {
            Location location = new Location { City = city, Neighborhood = neighborhood, PostalCode = postalCode };
            context.Locations.Add(location);
            context.SaveChanges();
            return location;
        }

        public static IdentityUser AddUser(this ApplicationDbContext context, string email = "georgi.dimitrov@gmail.com")
        {
            IdentityUser user = new IdentityUser { Id = Guid.NewGuid().ToString(), UserName = email, Email = email };
            context.Users.Add(user);
            context.SaveChanges();
            return user;
        }

        public static Agent AddAgent(this ApplicationDbContext context, string firstName = "Ivan", string lastName = "Petrov", string phone = "+359888000001", string email = "ivan.petrov@abv.bg", string? agency = null)
        {
            IdentityUser user = context.AddUser(email);
            Agent agent = new Agent { FirstName = firstName, LastName = lastName, Phone = phone, AgencyName = agency, UserId = user.Id };
            context.Agents.Add(agent);
            context.SaveChanges();
            return agent;
        }

        public static Property AddProperty(
            this ApplicationDbContext context,
            Agent agent,
            Location location,
            string title = "Nice flat",
            decimal price = 100000,
            decimal area = 60,
            int bedrooms = 2,
            PropertyType type = PropertyType.Apartment,
            ListingType listing = ListingType.Sale,
            PropertyStatus status = PropertyStatus.Available,
            DateTime? createdOn = null)
        {
            Property property = new Property
            {
                Title = title,
                Description = "A description that is long enough",
                Price = price,
                Area = area,
                Bedrooms = bedrooms,
                Bathrooms = 1,
                PropertyType = type,
                ListingType = listing,
                Status = status,
                CreatedOn = createdOn ?? DateTime.Now,
                AgentId = agent.Id,
                LocationId = location.Id
            };

            context.Properties.Add(property);
            context.SaveChanges();
            return property;
        }

        public static PropertyImage AddImage(this ApplicationDbContext context, Property property, string url = "https://res.cloudinary.com/x/image/upload/a.jpg", string? publicId = "a", int sortOrder = 0)
        {
            PropertyImage image = new PropertyImage { Url = url, PublicId = publicId, SortOrder = sortOrder, PropertyId = property.Id };
            context.PropertyImages.Add(image);
            context.SaveChanges();
            return image;
        }

        public static FavoriteProperty AddFavorite(this ApplicationDbContext context, string userId, Property property, DateTime? createdOn = null)
        {
            FavoriteProperty favorite = new FavoriteProperty { UserId = userId, PropertyId = property.Id, CreatedOn = createdOn ?? DateTime.Now };
            context.Favorites.Add(favorite);
            context.SaveChanges();
            return favorite;
        }
    }
}
