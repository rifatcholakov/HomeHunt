using HomeHunt.Common;

namespace HomeHunt.Tests.Common
{
    public class HelpersTests
    {
        [Theory]
        [InlineData(null, "")]
        [InlineData("", "")]
        [InlineData("   ", "")]
        [InlineData("  two   bedroom  flat ", "two bedroom flat")]
        [InlineData("Sea\t\tGarden\n Varna", "Sea Garden Varna")]
        public void NormalizeWhitespace_CollapsesSpaces(string? input, string expected)
        {
            Assert.Equal(expected, Helpers.NormalizeWhitespace(input));
        }

        [Theory]
        [InlineData(null, "")]
        [InlineData("   ", "")]
        [InlineData("+359 888 123 456", "+359888123456")]
        [InlineData(" 0888\t123 ", "0888123")]
        public void NormalizePhoneNumber_RemovesSpaces(string? input, string expected)
        {
            Assert.Equal(expected, Helpers.NormalizePhoneNumber(input));
        }

        [Theory]
        [InlineData("plovdiv", "Plovdiv")]
        [InlineData("Burgas", "Burgas")]
        [InlineData("v", "V")]
        [InlineData("", "")]
        [InlineData("пловдив", "Пловдив")]
        [InlineData("велико търново", "Велико търново")]
        public void CapitalizeFirstLetter_ChangesFirstLetter(string input, string expected)
        {
            Assert.Equal(expected, Helpers.CapitalizeFirstLetter(input));
        }

        [Fact]
        public void CapitalizeFirstLetter_KeepsRestOfText()
        {
            Assert.Equal("Sofia LOZENETS", Helpers.CapitalizeFirstLetter("sofia LOZENETS"));
        }

        [Theory]
        [InlineData("homehunt-dev", "835190274611053", "kP2vQx9LrT4mZc7WsB1nYd8Ha6U", true)]
        [InlineData("", "835190274611053", "kP2vQx9LrT4mZc7WsB1nYd8Ha6U", false)]
        [InlineData("homehunt-dev", " ", "kP2vQx9LrT4mZc7WsB1nYd8Ha6U", false)]
        [InlineData("homehunt-dev", "835190274611053", "", false)]
        public void CloudinaryOptions_NeedsAllValues(string cloudName, string apiKey, string apiSecret, bool expected)
        {
            CloudinaryOptions options = new CloudinaryOptions
            {
                CloudName = cloudName,
                ApiKey = apiKey,
                ApiSecret = apiSecret
            };

            Assert.Equal(expected, options.IsConfigured);
        }

        [Fact]
        public void Roles_HasThreeRoles()
        {
            Assert.Equal(new[] { Roles.Administrator, Roles.Agent, Roles.User }, Roles.All);
        }
    }
}
