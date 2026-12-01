using HomeHunt.Common;
using HomeHunt.Service.Data.Images.Response;
using HomeHunt.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace HomeHunt.Tests.Services
{
    public class CloudinaryImageStorageServiceTests
    {
        private const string CloudinaryUrl = "https://res.cloudinary.com/homehunt-dev/image/upload/v1712345678/homehunt/properties/3f9a1c.jpg";

        private static CloudinaryImageStorageService Service(CloudinaryOptions? options = null)
        {
            return new CloudinaryImageStorageService(Options.Create(options ?? new CloudinaryOptions()), NullLogger<CloudinaryImageStorageService>.Instance);
        }

        private static CloudinaryOptions Configured()
        {
            return new CloudinaryOptions
            {
                CloudName = "homehunt-dev",
                ApiKey = "835190274611053",
                ApiSecret = "kP2vQx9LrT4mZc7WsB1nYd8Ha6U"
            };
        }

        [Fact]
        public async Task Upload_NotConfiguredReturnsMessage()
        {
            UploadImageResponseData result = await Service().UploadAsync(Stream.Null, "living-room.jpg");

            Assert.False(result.Succeeded);
            Assert.Equal(Messages.Property.ImageStorageNotConfiguredMessage, result.Error);
        }

        [Fact]
        public async Task Delete_NotConfiguredDoesNothing()
        {
            await Service().DeleteAsync(new[] { "homehunt/properties/3f9a1c", "homehunt/properties/b72d05" });
        }

        [Fact]
        public async Task Delete_NothingToDeleteSkipsCall()
        {
            await Service(Configured()).DeleteAsync(Array.Empty<string>());
        }

        [Fact]
        public async Task Upload_CancelledIsNotSwallowed()
        {
            using CancellationTokenSource cancelled = new CancellationTokenSource();
            cancelled.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Service(Configured()).UploadAsync(Stream.Null, "kitchen.jpg", cancelled.Token));
        }

        [Fact]
        public void GetResizedUrl_AddsTransformation()
        {
            string url = Service().GetResizedUrl(CloudinaryUrl, 400, 300);

            Assert.Equal("https://res.cloudinary.com/homehunt-dev/image/upload/c_fill,w_400,h_300,q_auto,f_auto/v1712345678/homehunt/properties/3f9a1c.jpg", url);
        }

        [Fact]
        public void GetFittedUrl_AddsTransformation()
        {
            string url = Service().GetFittedUrl(CloudinaryUrl, 1200);

            Assert.Equal("https://res.cloudinary.com/homehunt-dev/image/upload/c_limit,w_1200,q_auto,f_auto/v1712345678/homehunt/properties/3f9a1c.jpg", url);
        }

        [Theory]
        [InlineData("/images/default-property-image.png")]
        [InlineData("https://images.unsplash.com/photo-1502672260266-1c1ef2d93688.jpg")]
        [InlineData("https://res.cloudinary.com/homehunt-dev/image/fetch/photo.jpg")]
        public void Urls_NonCloudinaryUnchanged(string url)
        {
            Assert.Equal(url, Service().GetResizedUrl(url, 640, 480));
            Assert.Equal(url, Service().GetFittedUrl(url, 800));
        }
    }
}
