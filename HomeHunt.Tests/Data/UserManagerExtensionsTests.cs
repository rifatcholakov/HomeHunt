using HomeHunt.Data;
using HomeHunt.Tests.TestSupport;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace HomeHunt.Tests.Data
{
    public class UserManagerExtensionsTests
    {
        private readonly Mock<UserManager<IdentityUser>> _userManager = IdentityMocks.UserManager();
        private readonly IdentityUser _user = new IdentityUser { Id = "5c1e8a7b-24d3-4f60-9b1a-7e3d2c8f4a91" };

        public UserManagerExtensionsTests()
        {
            _userManager.Setup(m => m.RemoveFromRolesAsync(_user, It.IsAny<IEnumerable<string>>())).ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(m => m.AddToRoleAsync(_user, It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);
        }

        [Fact]
        public async Task SetSingleRole_AddsRole()
        {
            _userManager.Setup(m => m.GetRolesAsync(_user)).ReturnsAsync(new List<string>());

            IdentityResult result = await _userManager.Object.SetSingleRoleAsync(_user, "Agent");

            Assert.True(result.Succeeded);
            _userManager.Verify(m => m.AddToRoleAsync(_user, "Agent"), Times.Once);
            _userManager.Verify(m => m.RemoveFromRolesAsync(It.IsAny<IdentityUser>(), It.IsAny<IEnumerable<string>>()), Times.Never);
        }

        [Fact]
        public async Task SetSingleRole_RemovesOthers()
        {
            _userManager.Setup(m => m.GetRolesAsync(_user)).ReturnsAsync(new List<string> { "User", "Administrator" });

            IdentityResult result = await _userManager.Object.SetSingleRoleAsync(_user, "Agent");

            Assert.True(result.Succeeded);
            _userManager.Verify(m => m.RemoveFromRolesAsync(_user, It.Is<IEnumerable<string>>(r => r.SequenceEqual(new[] { "User", "Administrator" }))), Times.Once);
            _userManager.Verify(m => m.AddToRoleAsync(_user, "Agent"), Times.Once);
        }

        [Fact]
        public async Task SetSingleRole_AlreadySetDoesNothing()
        {
            _userManager.Setup(m => m.GetRolesAsync(_user)).ReturnsAsync(new List<string> { "Agent" });

            IdentityResult result = await _userManager.Object.SetSingleRoleAsync(_user, "Agent");

            Assert.True(result.Succeeded);
            _userManager.Verify(m => m.AddToRoleAsync(It.IsAny<IdentityUser>(), It.IsAny<string>()), Times.Never);
            _userManager.Verify(m => m.RemoveFromRolesAsync(It.IsAny<IdentityUser>(), It.IsAny<IEnumerable<string>>()), Times.Never);
        }

        [Fact]
        public async Task SetSingleRole_KeepsRoleDropsExtras()
        {
            _userManager.Setup(m => m.GetRolesAsync(_user)).ReturnsAsync(new List<string> { "Agent", "User" });

            IdentityResult result = await _userManager.Object.SetSingleRoleAsync(_user, "Agent");

            Assert.True(result.Succeeded);
            _userManager.Verify(m => m.RemoveFromRolesAsync(_user, It.Is<IEnumerable<string>>(r => r.Single() == "User")), Times.Once);
            _userManager.Verify(m => m.AddToRoleAsync(It.IsAny<IdentityUser>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task SetSingleRole_RemoveFailureStops()
        {
            _userManager.Setup(m => m.GetRolesAsync(_user)).ReturnsAsync(new List<string> { "User" });
            _userManager.Setup(m => m.RemoveFromRolesAsync(_user, It.IsAny<IEnumerable<string>>()))
                .ReturnsAsync(IdentityMocks.Failed("Could not remove the user from role"));

            IdentityResult result = await _userManager.Object.SetSingleRoleAsync(_user, "Agent");

            Assert.False(result.Succeeded);
            _userManager.Verify(m => m.AddToRoleAsync(It.IsAny<IdentityUser>(), It.IsAny<string>()), Times.Never);
        }
    }
}
