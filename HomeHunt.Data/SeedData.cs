using HomeHunt.Data.Models;
using HomeHunt.Common.Enums;

namespace HomeHunt.Data
{
    public static class SeedData
    {
        public static Location[] GetLocations()
        {
            return new Location[]
            {
                new Location { Id = 1, City = "Sofia", Neighborhood = "Lozenets", PostalCode = "1164" },
                new Location { Id = 2, City = "Sofia", Neighborhood = "Mladost", PostalCode = "1750" },
                new Location { Id = 3, City = "Sofia", Neighborhood = "Lyulin", PostalCode = "1360" },
                new Location { Id = 4, City = "Plovdiv", Neighborhood = "Kapana", PostalCode = "4000" },
                new Location { Id = 5, City = "Plovdiv", Neighborhood = "Trakia", PostalCode = "4023" },
                new Location { Id = 6, City = "Varna", Neighborhood = "Chaika", PostalCode = "9010" },
                new Location { Id = 7, City = "Varna", Neighborhood = "Briz", PostalCode = "9027" },
                new Location { Id = 8, City = "Burgas", Neighborhood = "Lazur", PostalCode = "8000" },
                new Location { Id = 9, City = "Blagoevgrad", Neighborhood = "Varosha", PostalCode = "2700" }
            };
        }

        public static DemoAgent[] GetDemoAgents()
        {
            return new DemoAgent[]
            {
                new DemoAgent(1, "ivan.petrov@homehunt.com", "Ivan", "Petrov", "+359888100001", "Sunrise Estates"),
                new DemoAgent(2, "maria.georgieva@homehunt.com", "Maria", "Georgieva", "+359888100002", "Sunrise Estates"),
                new DemoAgent(3, "georgi.dimitrov@homehunt.com", "Georgi", "Dimitrov", "+359888100003", "Balkan Homes"),
                new DemoAgent(4, "elena.stoyanova@homehunt.com", "Elena", "Stoyanova", "+359888100004", "Balkan Homes"),
                new DemoAgent(5, "nikolay.ivanov@homehunt.com", "Nikolay", "Ivanov", "+359888100005", "Black Sea Realty"),
                new DemoAgent(6, "desislava.koleva@homehunt.com", "Desislava", "Koleva", "+359888100006", "Black Sea Realty"),
                new DemoAgent(7, "stefan.hristov@homehunt.com", "Stefan", "Hristov", "+359888100007", "Rhodope Properties")
            };
        }

        public static Property[] GetProperties()
        {
            return new Property[]
            {
                new Property
                {
                    Id = 1,
                    Title = "Bright two-bedroom apartment in Lozenets",
                    Description = "Renovated apartment close to the park with a large living room, a balcony and a parking spot in the garage.",
                    Price = 185000,
                    Area = 82,
                    Bedrooms = 2,
                    Bathrooms = 1,
                    PropertyType = PropertyType.Apartment,
                    ListingType = ListingType.Sale,
                    Status = PropertyStatus.Available,
                    LocationId = 1,
                    AgentId = 1,
                    Images = Photos(
                            "1502672260266-1c1ef2d93688",
                            "1484154218962-a197022b5858",
                            "1522771739844-6a9f6d5f14af",
                            "1584622650111-993a426fbf0a",
                            "1493663284031-b7e3aefcae8e"),
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-2)
                },
                new Property
                {
                    Id = 2,
                    Title = "Modern studio near the metro",
                    Description = "Fully furnished studio with a small kitchen and a new bathroom. A five minute walk to the metro station.",
                    Price = 650,
                    Area = 36,
                    Bedrooms = 1,
                    Bathrooms = 1,
                    PropertyType = PropertyType.Studio,
                    ListingType = ListingType.Rent,
                    Status = PropertyStatus.Available,
                    LocationId = 2,
                    AgentId = 1,
                    Images = Photos("1493809842364-78817add7ffb", "1531835551805-16d864c8d311", "1513694203232-719a280e022f"),
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-1)
                },
                new Property
                {
                    Id = 3,
                    Title = "Three-bedroom apartment in Mladost",
                    Description = "Large apartment on the fifth floor with a lift, two terraces and a view of Vitosha mountain.",
                    Price = 158000,
                    Area = 105,
                    Bedrooms = 3,
                    Bathrooms = 2,
                    PropertyType = PropertyType.Apartment,
                    ListingType = ListingType.Sale,
                    Status = PropertyStatus.Reserved,
                    LocationId = 2,
                    AgentId = 2,
                    Images = Photos(
                            "1560448204-e02f11c3d0e2",
                            "1560448205-17d3a46c84de",
                            "1540518614846-7eded433c457",
                            "1560440021-33f9b867899d"),
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-9)
                },
                new Property
                {
                    Id = 4,
                    Title = "Office space in Business Park",
                    Description = "Open space office with two meeting rooms, air conditioning and four parking places.",
                    Price = 2400,
                    Area = 160,
                    Bedrooms = 0,
                    Bathrooms = 2,
                    PropertyType = PropertyType.Office,
                    ListingType = ListingType.Rent,
                    Status = PropertyStatus.Available,
                    LocationId = 2,
                    AgentId = 3,
                    Images = Photos(
                            "1497366811353-6870744d04b2",
                            "1497366216548-37526070297c",
                            "1497215728101-856f4ea42174",
                            "1486406146926-c627a92ad1ab"),
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-12)
                },
                new Property
                {
                    Id = 5,
                    Title = "Two-bedroom apartment for rent in Lyulin",
                    Description = "Unfurnished apartment with central heating, ready to move in. Pets are allowed.",
                    Price = 520,
                    Area = 70,
                    Bedrooms = 2,
                    Bathrooms = 1,
                    PropertyType = PropertyType.Apartment,
                    ListingType = ListingType.Rent,
                    Status = PropertyStatus.Rented,
                    LocationId = 3,
                    AgentId = 4,
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-20)
                },
                new Property
                {
                    Id = 6,
                    Title = "Loft in the heart of Kapana",
                    Description = "Creative loft in the old creative quarter of Plovdiv with high ceilings, exposed bricks and a lot of natural light.",
                    Price = 139000,
                    Area = 78,
                    Bedrooms = 1,
                    Bathrooms = 1,
                    PropertyType = PropertyType.Apartment,
                    ListingType = ListingType.Sale,
                    Status = PropertyStatus.Available,
                    LocationId = 4,
                    AgentId = 4,
                    Images = Photos(
                            "1536376072261-38c75010e6c9",
                            "1522708323590-d24dbb6b0267",
                            "1524758631624-e2822e304c36",
                            "1565182999561-18d7dc61c393"),
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-3)
                },
                new Property
                {
                    Id = 7,
                    Title = "Small shop on the main street",
                    Description = "Ground floor shop with a big window on a busy pedestrian street. Suitable for a cafe or a boutique.",
                    Price = 1100,
                    Area = 45,
                    Bedrooms = 0,
                    Bathrooms = 1,
                    PropertyType = PropertyType.Commercial,
                    ListingType = ListingType.Rent,
                    Status = PropertyStatus.Available,
                    LocationId = 4,
                    AgentId = 3,
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-6)
                },
                new Property
                {
                    Id = 8,
                    Title = "Sea view apartment in Chaika",
                    Description = "Two-bedroom apartment with a big terrace and a view of the sea. The building has an elevator and a guarded parking.",
                    Price = 245000,
                    Area = 95,
                    Bedrooms = 2,
                    Bathrooms = 2,
                    PropertyType = PropertyType.Apartment,
                    ListingType = ListingType.Sale,
                    Status = PropertyStatus.Available,
                    LocationId = 6,
                    AgentId = 5,
                    Images = Photos(
                            "1600210492486-724fe5c67fb0",
                            "1583847268964-b28dc8f51f92",
                            "1560185007-cde436f6a4d0",
                            "1507652313519-d4e9174996dd"),
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-1)
                },
                new Property
                {
                    Id = 9,
                    Title = "Luxury house in Briz",
                    Description = "Modern house with a swimming pool, three bathrooms and a smart heating system. Quiet area near the forest.",
                    Price = 560000,
                    Area = 310,
                    Bedrooms = 5,
                    Bathrooms = 4,
                    PropertyType = PropertyType.House,
                    ListingType = ListingType.Sale,
                    Status = PropertyStatus.Reserved,
                    LocationId = 7,
                    AgentId = 5,
                    Images = Photos(
                            "1600596542815-ffad4c1539a9",
                            "1613490493576-7fde63acd811",
                            "1600047509807-ba8f99d2cdde",
                            "1600585154340-be6161a56a0c",
                            "1600607687939-ce8a6c25118c",
                            "1604014237800-1c9102c219da",
                            "1600585152220-90363fe7e115",
                            "1564013799919-ab600027ffc6"),
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-7)
                },
                new Property
                {
                    Id = 10,
                    Title = "Apartment in Lazur near the park",
                    Description = "Two-bedroom apartment next to the Sea Garden, on the third floor of a well maintained building.",
                    Price = 128000,
                    Area = 76,
                    Bedrooms = 2,
                    Bathrooms = 1,
                    PropertyType = PropertyType.Apartment,
                    ListingType = ListingType.Sale,
                    Status = PropertyStatus.Sold,
                    LocationId = 8,
                    AgentId = 6,
                    Images = Photos("1586023492125-27b2c045efd7", "1555041469-a586c61ea9bc"),
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-30)
                },
                new Property
                {
                    Id = 11,
                    Title = "Building plot in Briz",
                    Description = "Flat plot of land in a developing area with electricity and water at the border. Permission for a house up to three floors.",
                    Price = 95000,
                    Area = 600,
                    Bedrooms = 0,
                    Bathrooms = 0,
                    PropertyType = PropertyType.Land,
                    ListingType = ListingType.Sale,
                    Status = PropertyStatus.Available,
                    LocationId = 7,
                    AgentId = 5,
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-18)
                },
                new Property
                {
                    Id = 12,
                    Title = "House with mountain view in Varosha",
                    Description = "Old house in good condition, with a big yard and a view of Pirin mountain. Needs a small renovation.",
                    Price = 175000,
                    Area = 150,
                    Bedrooms = 3,
                    Bathrooms = 2,
                    PropertyType = PropertyType.House,
                    ListingType = ListingType.Sale,
                    Status = PropertyStatus.Available,
                    LocationId = 9,
                    AgentId = 7,
                    Images = Photos(
                            "1558036117-15d82a90b9b1",
                            "1449844908441-8829872d2607",
                            "1568605114967-8130f3a36994",
                            "1464146072230-91cabc968266"),
                    CreatedOn = new DateTime(2026, 10, 1).AddDays(-13)
                }
            };
        }

        private static List<PropertyImage> Photos(params string[] photoIds)
        {
            return photoIds
                .Select((photoId, index) => new PropertyImage
                {
                    Url = $"https://images.unsplash.com/photo-{photoId}?auto=format&fit=crop&w=800&q=70",
                    SortOrder = index
                })
                .ToList();
        }
    }
}
