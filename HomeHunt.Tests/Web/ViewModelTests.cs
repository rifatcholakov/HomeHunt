using System.ComponentModel.DataAnnotations;
using HomeHunt.Common;
using HomeHunt.Common.Enums;
using HomeHunt.Models;
using HomeHunt.ViewModels;

namespace HomeHunt.Tests.Web
{
    public class ViewModelTests
    {
        private static List<ValidationResult> Validate(object model)
        {
            List<ValidationResult> results = new List<ValidationResult>();
            Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
            return results;
        }

        private static string[] ErrorsFor(object model, string member)
        {
            return Validate(model).Where(r => r.MemberNames.Contains(member)).Select(r => r.ErrorMessage!).ToArray();
        }


        [Fact]
        public void AgentForm_TrimsNames()
        {
            AgentFormViewModel model = new AgentFormViewModel { FirstName = "  Anna   Maria ", LastName = "\tGeorgieva " };

            Assert.Equal("Anna Maria", model.FirstName);
            Assert.Equal("Georgieva", model.LastName);
        }

        [Fact]
        public void AgentForm_TrimsEmailPhoneAndAgency()
        {
            AgentFormViewModel model = new AgentFormViewModel
            {
                Email = " maria.g@abv.bg ",
                Phone = "+359 877 654 321",
                AgencyName = "  Sofia    Estates "
            };

            Assert.Equal("maria.g@abv.bg", model.Email);
            Assert.Equal("+359877654321", model.Phone);
            Assert.Equal("Sofia Estates", model.AgencyName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AgentForm_BlankAgency_Null(string? agency)
        {
            Assert.Null(new AgentFormViewModel { AgencyName = agency }.AgencyName);
        }

        [Fact]
        public void AgentForm_NullText_Empty()
        {
            AgentFormViewModel model = new AgentFormViewModel { FirstName = null!, LastName = null!, Email = null!, Phone = null! };

            Assert.Equal(string.Empty, model.FirstName);
            Assert.Equal(string.Empty, model.LastName);
            Assert.Equal(string.Empty, model.Email);
            Assert.Equal(string.Empty, model.Phone);
        }

        [Fact]
        public void ChangeRoleInput_TrimsFields()
        {
            ChangeRoleInputModel model = new ChangeRoleInputModel
            {
                FirstName = " Ivan  ",
                LastName = " Petrov ",
                Phone = "+359 888 123 456",
                AgencyName = "   "
            };

            Assert.Equal("Ivan", model.FirstName);
            Assert.Equal("Petrov", model.LastName);
            Assert.Equal("+359888123456", model.Phone);
            Assert.Null(model.AgencyName);
        }

        [Fact]
        public void ChangeRoleInput_CollapsesAgencySpaces()
        {
            Assert.Equal("Imoti Plus", new ChangeRoleInputModel { AgencyName = " Imoti   Plus " }.AgencyName);
        }

        [Fact]
        public void LocationForm_TrimsFields()
        {
            LocationFormViewModel model = new LocationFormViewModel { City = "  Veliko   Tarnovo ", Neighborhood = " Old  Town", PostalCode = " 5000 " };

            Assert.Equal("Veliko Tarnovo", model.City);
            Assert.Equal("Old Town", model.Neighborhood);
            Assert.Equal("5000", model.PostalCode);
        }

        [Fact]
        public void PropertyForm_TrimsTitle()
        {
            PropertyFormViewModel model = new PropertyFormViewModel { Title = "  Two-bedroom   apartment in Lozenets " };

            Assert.Equal("Two-bedroom apartment in Lozenets", model.Title);
        }

        [Fact]
        public void PropertyForm_TrimsDescription_KeepsInnerSpaces()
        {
            PropertyFormViewModel model = new PropertyFormViewModel { Description = "  Spacious living room\n\nSouth   facing balcony  " };

            Assert.Equal("Spacious living room\n\nSouth   facing balcony", model.Description);
        }

        [Fact]
        public void PropertyForm_NullDescription_Empty()
        {
            Assert.Equal(string.Empty, new PropertyFormViewModel { Description = null! }.Description);
        }


        [Fact]
        public void AgentForm_Valid()
        {
            Assert.Empty(Validate(new AgentFormViewModel { FirstName = "Maria", LastName = "Georgieva", Email = "maria.g@abv.bg", Phone = "+359877654321" }));
        }

        [Fact]
        public void AgentForm_EmptyRequired()
        {
            AgentFormViewModel model = new AgentFormViewModel();

            Assert.Contains(Messages.Agent.FirstNameRequiredMessage, ErrorsFor(model, nameof(model.FirstName)));
            Assert.Contains(Messages.Agent.LastNameRequiredMessage, ErrorsFor(model, nameof(model.LastName)));
            Assert.Contains(Messages.Agent.EmailRequiredMessage, ErrorsFor(model, nameof(model.Email)));
            Assert.Contains(Messages.Agent.PhoneRequiredMessage, ErrorsFor(model, nameof(model.Phone)));
        }

        [Theory]
        [InlineData("0888123456")]
        [InlineData("+35988")]
        [InlineData("+359abc123456")]
        public void AgentForm_BadPhone(string phone)
        {
            AgentFormViewModel model = new AgentFormViewModel { FirstName = "Ivan", LastName = "Petrov", Email = "ivan.petrov@gmail.com", Phone = phone };

            Assert.Contains(Messages.Agent.PhoneFormatMessage, ErrorsFor(model, nameof(model.Phone)));
        }

        [Fact]
        public void AgentForm_BadEmail()
        {
            AgentFormViewModel model = new AgentFormViewModel { Email = "ivan.petrovgmail.com" };

            Assert.Contains(Messages.Agent.EmailInvalidMessage, ErrorsFor(model, nameof(model.Email)));
        }

        [Fact]
        public void AgentCreate_PasswordLength()
        {
            AgentCreateViewModel model = new AgentCreateViewModel { Password = "" };
            Assert.Contains(Messages.Account.PasswordRequiredMessage, ErrorsFor(model, nameof(model.Password)));

            model.Password = "12";
            Assert.NotEmpty(ErrorsFor(model, nameof(model.Password)));

            model.Password = "123456";
            Assert.Empty(ErrorsFor(model, nameof(model.Password)));
        }

        [Fact]
        public void AgentRegister_PasswordMismatch()
        {
            AgentRegisterViewModel model = new AgentRegisterViewModel { Password = "Parola123", ConfirmPassword = "Parola321" };
            Assert.Contains(Messages.Account.ConfirmPasswordMismatchMessage, ErrorsFor(model, nameof(model.ConfirmPassword)));

            model.ConfirmPassword = "Parola123";
            Assert.Empty(ErrorsFor(model, nameof(model.ConfirmPassword)));

            model.ConfirmPassword = "";
            Assert.Contains(Messages.Account.ConfirmPasswordRequiredMessage, ErrorsFor(model, nameof(model.ConfirmPassword)));
        }

        [Fact]
        public void LocationForm_PostalCode()
        {
            LocationFormViewModel model = new LocationFormViewModel { City = "Sofia", Neighborhood = "Lozenets", PostalCode = "12345" };
            Assert.Contains(Messages.Location.PostalCodeFormatMessage, ErrorsFor(model, nameof(model.PostalCode)));

            model.PostalCode = "1164";
            Assert.Empty(Validate(model));

            model.PostalCode = "";
            Assert.Contains(Messages.Location.PostalCodeRequiredMessage, ErrorsFor(model, nameof(model.PostalCode)));
        }

        [Fact]
        public void PropertyForm_PriceAreaRange()
        {
            PropertyFormViewModel model = new PropertyFormViewModel();
            Assert.Contains(Messages.Property.PriceRequiredMessage, ErrorsFor(model, nameof(model.Price)));
            Assert.Contains(Messages.Property.AreaRequiredMessage, ErrorsFor(model, nameof(model.Area)));
            Assert.Contains(Messages.Property.LocationRequiredMessage, ErrorsFor(model, nameof(model.LocationId)));
            Assert.Contains(Messages.Property.AgentRequiredMessage, ErrorsFor(model, nameof(model.AgentId)));

            model.Price = -1;
            model.Area = 0;
            Assert.NotEmpty(ErrorsFor(model, nameof(model.Price)));
            Assert.NotEmpty(ErrorsFor(model, nameof(model.Area)));
        }

        [Fact]
        public void PropertyForm_BadEnum()
        {
            PropertyFormViewModel model = new PropertyFormViewModel { PropertyType = (PropertyType)99, ListingType = (ListingType)99, Status = (PropertyStatus)99 };

            Assert.Contains(Messages.Property.PropertyTypeInvalidMessage, ErrorsFor(model, nameof(model.PropertyType)));
            Assert.Contains(Messages.Property.ListingTypeInvalidMessage, ErrorsFor(model, nameof(model.ListingType)));
            Assert.Contains(Messages.Property.StatusInvalidMessage, ErrorsFor(model, nameof(model.Status)));
        }

        [Fact]
        public void PropertyForm_StartsAvailable()
        {
            Assert.Equal(PropertyStatus.Available, new PropertyFormViewModel().Status);
        }

        [Fact]
        public void PropertySearch_NegativeFilters()
        {
            PropertySearchViewModel model = new PropertySearchViewModel { MinPrice = -1, MaxPrice = -1, MinBedrooms = -1, MinArea = -1 };

            Assert.NotEmpty(ErrorsFor(model, nameof(model.MinPrice)));
            Assert.NotEmpty(ErrorsFor(model, nameof(model.MaxPrice)));
            Assert.NotEmpty(ErrorsFor(model, nameof(model.MinBedrooms)));
            Assert.NotEmpty(ErrorsFor(model, nameof(model.MinArea)));
        }

        [Fact]
        public void PropertySearch_Defaults()
        {
            PropertySearchViewModel defaults = new PropertySearchViewModel();
            Assert.Equal(SortOptions.Newest, defaults.SortBy);
            Assert.Equal(1, defaults.Page);
            Assert.Equal(1, defaults.TotalPages);
            Assert.Empty(Validate(defaults));
        }


        [Fact]
        public void Pagination_ShowsWindow()
        {
            PaginationViewModel model = new PaginationViewModel { CurrentPage = 10, TotalPages = 20 };

            Assert.Equal(new[] { 1, 8, 9, 10, 11, 12, 20 }, model.VisiblePages);
        }

        [Fact]
        public void Pagination_FewPages()
        {
            Assert.Equal(new[] { 1, 2, 3 }, new PaginationViewModel { CurrentPage = 1, TotalPages = 3 }.VisiblePages);
        }

        [Fact]
        public void Pagination_NoPages()
        {
            Assert.Empty(new PaginationViewModel { CurrentPage = 1, TotalPages = 0 }.VisiblePages);
        }

        [Theory]
        [InlineData(0, 5, 0)]
        [InlineData(10, 5, 50)]
        [InlineData(3, 1, 33)]
        [InlineData(10, 10, 100)]
        public void Dashboard_Percentage(int total, int count, int expected)
        {
            Assert.Equal(expected, new DashboardViewModel { PropertyCount = total }.Percentage(count));
        }

        [Fact]
        public void Agents_NoAgency_Independent()
        {
            Assert.Equal(DisplayConstants.IndependentAgent, new AgentListViewModel().AgencyDisplayName);
            Assert.Equal(DisplayConstants.IndependentAgent, new AgentDetailsViewModel().AgencyDisplayName);
            Assert.Equal("Imoti Plus", new AgentListViewModel { AgencyName = "Imoti Plus" }.AgencyDisplayName);
            Assert.Equal("Imoti Plus", new AgentDetailsViewModel { AgencyName = "Imoti Plus" }.AgencyDisplayName);
        }

        [Fact]
        public void UserList_IsAdministrator()
        {
            Assert.True(new UserListViewModel { Roles = new List<string> { Roles.Administrator } }.IsAdministrator);
            Assert.False(new UserListViewModel { Roles = new List<string> { Roles.Agent } }.IsAdministrator);
        }

        [Fact]
        public void ErrorModel_ShowRequestId()
        {
            Assert.True(new ErrorViewModel { RequestId = "0HN7K2P4F8Q3V:00000001" }.ShowRequestId);
            Assert.False(new ErrorViewModel { RequestId = "" }.ShowRequestId);
            Assert.False(new ErrorViewModel { RequestId = null }.ShowRequestId);
        }

        [Fact]
        public void HomeViewModel_Defaults()
        {
            Assert.Empty(new HomeViewModel().RecentProperties);
            Assert.Empty(new HomeViewModel().Cities);
            Assert.Empty(new HomeViewModel().CityCounts);
        }

        [Fact]
        public void PropertyViewModels_Defaults()
        {
            Assert.Empty(new LocationDetailsViewModel().Properties);
            Assert.Empty(new PropertyDetailsViewModel().Images);
            Assert.Empty(new PropertyFormViewModel().Images);
        }

        [Fact]
        public void PlainViewModels_Defaults()
        {
            Assert.Empty(new DashboardViewModel().TopAgents);
            Assert.Empty(new DashboardViewModel().RecentProperties);
            Assert.Empty(new ChangeRoleViewModel().RoleOptions);
            Assert.Empty(new PagedViewModel<int>().Items);
            Assert.Null(new UserIndexViewModel().Search);
        }
    }
}
