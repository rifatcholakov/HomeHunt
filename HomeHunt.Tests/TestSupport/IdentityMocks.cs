using Microsoft.AspNetCore.Identity;
using Moq;

namespace HomeHunt.Tests.TestSupport
{
    public static class IdentityMocks
    {
        public static Mock<UserManager<IdentityUser>> UserManager()
        {
            return new Mock<UserManager<IdentityUser>>(
                Mock.Of<IUserStore<IdentityUser>>(),
                null!, null!, null!, null!, null!, null!, null!, null!);
        }

        public static IdentityResult Failed(string description)
        {
            return IdentityResult.Failed(new IdentityError { Description = description });
        }
    }
}
