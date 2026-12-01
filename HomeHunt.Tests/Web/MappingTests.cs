using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Mapping;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Agents.Request;
using HomeHunt.Service.Data.Dashboard.Response;
using HomeHunt.Service.Data.Images.Request;
using HomeHunt.Service.Data.Locations.Request;
using HomeHunt.Service.Data.Properties.Request;
using HomeHunt.Service.Data.Users.Request;
using HomeHunt.Service.Data.Users.Response;
using HomeHunt.Tests.TestSupport;
using HomeHunt.ViewModels;
using Microsoft.AspNetCore.Http;

namespace HomeHunt.Tests.Web
{
    public class MappingTests
    {
        [Fact]
        public void Config_IsValid()
        {
            WebTestSupport.MapperConfiguration.AssertConfigurationIsValid();
        }


        [Fact]
        public void ImageOrder_ExistingAndNew()
        {
            List<ImageOrderRequestData> order = new ImageOrderConverter().Convert(
                new List<string> { "e12", "n0", "e3", "n2" }, new List<ImageOrderRequestData>(), null!);

            Assert.Equal(4, order.Count);
            Assert.Equal(12, order[0].ExistingImageId);
            Assert.Null(order[0].NewImageIndex);
            Assert.Equal(0, order[1].NewImageIndex);
            Assert.Null(order[1].ExistingImageId);
            Assert.Equal(3, order[2].ExistingImageId);
            Assert.Equal(2, order[3].NewImageIndex);
        }

        [Theory]
        [InlineData("")]
        [InlineData("e")]
        [InlineData("x5")]
        [InlineData("eabc")]
        [InlineData("n-")]
        public void ImageOrder_SkipsBadTokens(string token)
        {
            List<ImageOrderRequestData> order = WebTestSupport.Mapper.Map<List<ImageOrderRequestData>>(new List<string> { token, "e1" });

            Assert.Equal(1, Assert.Single(order).ExistingImageId);
        }


        [Fact]
        public void PagedResponse_MapsItemsAndPaging()
        {
            PagedResponseData<GetUserResponseData> source = new PagedResponseData<GetUserResponseData>
            {
                Items = new List<GetUserResponseData> { new GetUserResponseData { Id = "6c1f0a9e-2b47-4d85-a3c6-8e5d7f1b9a02", Email = "ivan.petrov@gmail.com" } },
                Page = 3,
                TotalPages = 9,
                TotalCount = 85
            };

            PagedViewModel<UserListViewModel> result = WebTestSupport.Mapper.Map<PagedViewModel<UserListViewModel>>(source, o => { });

            Assert.Equal("ivan.petrov@gmail.com", Assert.Single(result.Items).Email);
            Assert.Equal(3, result.Pagination.CurrentPage);
            Assert.Equal(9, result.Pagination.TotalPages);
        }


        [Fact]
        public void Dashboard_FillsZeros()
        {
            GetDashboardResponseData source = new GetDashboardResponseData
            {
                StatusCounts = new List<GetStatusCountResponseData>
                {
                    new GetStatusCountResponseData { Status = PropertyStatus.Rented, Count = 2 }
                }
            };

            DashboardViewModel model = WebTestSupport.Mapper.Map<DashboardViewModel>(source);

            Assert.Equal(Enum.GetValues<PropertyStatus>(), model.StatusCounts.Select(s => s.Status));
            Assert.Equal(2, model.StatusCounts.Single(s => s.Status == PropertyStatus.Rented).Count);
            Assert.Equal(1, model.StatusCounts.Count(s => s.Count > 0));
        }


        [Fact]
        public void UserList_IsCurrentUser()
        {
            string userId = "d3a7b5c1-8f26-4e90-b1d4-6a2c9e0f7385";
            string otherUserId = "91e4f6a8-0c3b-47d2-8e5a-b7d1c9f20463";
            GetUserResponseData user = new GetUserResponseData { Id = userId };

            Assert.True(WebTestSupport.Mapper.Map<UserListViewModel>(user, o => o.Items[MappingItemKeys.CurrentUserId] = userId).IsCurrentUser);
            Assert.False(WebTestSupport.Mapper.Map<UserListViewModel>(user, o => o.Items[MappingItemKeys.CurrentUserId] = otherUserId).IsCurrentUser);
            Assert.False(WebTestSupport.Mapper.Map<UserListViewModel>(user, o => { }).IsCurrentUser);
        }

        [Fact]
        public void ChangeRole_PreselectsRole()
        {
            string userId = "5b8e2d10-7a94-4c3f-96e1-d0a4b7c83f59";
            GetUserResponseData user = new GetUserResponseData
            {
                Id = userId,
                Email = "maria.g@abv.bg",
                Roles = new List<string> { Roles.Agent },
                AgentId = 4
            };

            ChangeRoleViewModel model = WebTestSupport.Mapper.Map<ChangeRoleViewModel>(user);

            Assert.Equal(userId, model.UserId);
            Assert.Equal(Roles.Agent, model.CurrentRole);
            Assert.True(model.HasAgentProfile);
            Assert.Equal(Roles.All, model.RoleOptions.Select(o => o.Text));
            Assert.Equal(Roles.Agent, model.Input.NewRole);
        }

        [Fact]
        public void ChangeRole_NoRoles_Defaults()
        {
            ChangeRoleViewModel model = WebTestSupport.Mapper.Map<ChangeRoleViewModel>(new GetUserResponseData { Id = "a82c4e6f-1d95-4b07-8f3a-2e7c0d9b5416" });

            Assert.Equal(string.Empty, model.CurrentRole);
            Assert.False(model.HasAgentProfile);
            Assert.Equal(string.Empty, model.Input.NewRole);
        }

        [Fact]
        public void ChangeRoleInput_MapsToRequest()
        {
            ChangeUserRoleRequestData request = WebTestSupport.Mapper.Map<ChangeUserRoleRequestData>(
                new ChangeRoleInputModel
                {
                    NewRole = Roles.Agent,
                    FirstName = "Ivan",
                    LastName = "Petrov",
                    Phone = "+359888123456",
                    AgencyName = "Imoti Plus"
                });

            Assert.Equal(string.Empty, request.UserId);
            Assert.Equal(Roles.Agent, request.NewRole);
            Assert.Equal("Imoti Plus", request.AgencyName);
        }


        [Fact]
        public void Search_MapsFilters()
        {
            SearchPropertiesRequestData request = WebTestSupport.Mapper.Map<SearchPropertiesRequestData>(new PropertySearchViewModel
            {
                City = "Sofia",
                PropertyType = PropertyType.House,
                MinPrice = 80000,
                MaxPrice = 150000,
                MinBedrooms = 2,
                MinArea = 55,
                SortBy = SortOptions.PriceAsc,
                Page = 3
            });

            Assert.Equal("Sofia", request.City);
            Assert.Equal(PropertyType.House, request.PropertyType);
            Assert.Equal(150000, request.MaxPrice);
            Assert.Equal(3, request.Page);
            Assert.Equal(DisplayConstants.PropertiesPageSize, request.PageSize);
        }

        [Fact]
        public void UploadedFile_MapsToImageRequest()
        {
            IFormFile file = FormFiles.Create("living-room.jpg", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

            ImageUploadRequestData request = WebTestSupport.Mapper.Map<ImageUploadRequestData>(file);

            Assert.NotNull(request.Content);
            using MemoryStream copy = new MemoryStream();
            request.Content.CopyTo(copy);
            Assert.Equal(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, copy.ToArray());
        }

        [Fact]
        public void PropertyForm_MapsToUpdate()
        {
            PropertyFormViewModel form = new PropertyFormViewModel
            {
                Title = "Two-bedroom apartment in Lozenets",
                Description = "Bright apartment on the fourth floor, close to the metro and the park",
                Price = 185000,
                Area = 78,
                LocationId = 5,
                AgentId = 7,
                RemoveImageIds = new List<int> { 14 },
                ImageOrder = new List<string> { "e6" }
            };

            UpdatePropertyRequestData request = WebTestSupport.Mapper.Map<UpdatePropertyRequestData>(form);

            Assert.Equal(5, request.LocationId);
            Assert.Equal(7, request.AgentId);
            Assert.Equal(new[] { 14 }, request.RemoveImageIds);
            Assert.Equal(6, Assert.Single(request.ImageOrder).ExistingImageId);
        }


        [Fact]
        public void AgentUpgrade_Maps()
        {
            UpgradeToAgentRequestData request = WebTestSupport.Mapper.Map<UpgradeToAgentRequestData>(
                new AgentUpgradeViewModel { FirstName = "Maria", LastName = "Georgieva", Phone = "+359877654321" });

            Assert.Equal(string.Empty, request.UserId);
            Assert.Equal("Maria", request.FirstName);
        }

        [Fact]
        public void LocationForm_MapsToSave()
        {
            SaveLocationRequestData request = WebTestSupport.Mapper.Map<SaveLocationRequestData>(
                new LocationFormViewModel { City = "Sofia", Neighborhood = "Lozenets", PostalCode = "1164" });

            Assert.Equal("Sofia", request.City);
            Assert.Equal("1164", request.PostalCode);
        }
    }
}
