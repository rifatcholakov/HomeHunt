using HomeHunt.Common;
using HomeHunt.Data.Models;
using HomeHunt.Service.Data.Images;
using HomeHunt.Service.Data.Images.Request;
using HomeHunt.Service.Data.Images.Response;
using HomeHunt.Service.Data.Properties.Request;
using HomeHunt.Services;
using Moq;

namespace HomeHunt.Tests.Services
{
    public class PropertyImageManagerTests
    {
        private const string Balcony = "homehunt/properties/a41c9e";
        private const string Kitchen = "homehunt/properties/b72d05";
        private const string Bedroom = "homehunt/properties/c18f3a";
        private const string Hallway = "homehunt/properties/d90e66";

        private readonly Mock<IImageStorageService> _storage = new Mock<IImageStorageService>();
        private readonly PropertyImageManager _manager;

        public PropertyImageManagerTests()
        {
            _manager = new PropertyImageManager(_storage.Object);
        }

        private static ImageUploadRequestData File(string name) => new ImageUploadRequestData { FileName = name, Content = Stream.Null };

        private static PropertyImage Image(int id, int sortOrder, string publicId) => new PropertyImage { Id = id, SortOrder = sortOrder, PublicId = publicId };

        [Fact]
        public async Task Upload_ReturnsImagePerFile()
        {
            _storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), "living-room.jpg", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UploadImageResponseData
                {
                    Succeeded = true,
                    Url = "https://res.cloudinary.com/homehunt-dev/image/upload/v1712345678/homehunt/properties/a41c9e.jpg",
                    PublicId = Balcony
                });
            _storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), "kitchen.jpg", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UploadImageResponseData
                {
                    Succeeded = true,
                    Url = "https://res.cloudinary.com/homehunt-dev/image/upload/v1712345679/homehunt/properties/b72d05.jpg",
                    PublicId = Kitchen
                });

            ImageUploadBatch batch = await _manager.UploadAsync(new[] { File("living-room.jpg"), File("kitchen.jpg") });

            Assert.Null(batch.Error);
            Assert.Equal(new[] { Balcony, Kitchen }, batch.Images.Select(i => i.PublicId));
            Assert.Equal(new[]
            {
                "https://res.cloudinary.com/homehunt-dev/image/upload/v1712345678/homehunt/properties/a41c9e.jpg",
                "https://res.cloudinary.com/homehunt-dev/image/upload/v1712345679/homehunt/properties/b72d05.jpg"
            }, batch.Images.Select(i => i.Url));
        }

        [Fact]
        public async Task Upload_StorageErrorKeepsGoodImages()
        {
            _storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), "bedroom.jpg", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UploadImageResponseData
                {
                    Succeeded = true,
                    Url = "https://res.cloudinary.com/homehunt-dev/image/upload/v1712345680/homehunt/properties/c18f3a.jpg",
                    PublicId = Bedroom
                });
            _storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), "floor-plan.jpg", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UploadImageResponseData { Succeeded = false, Error = "File is larger than 10 MB" });

            ImageUploadBatch batch = await _manager.UploadAsync(new[] { File("bedroom.jpg"), File("floor-plan.jpg") });

            Assert.Equal("File is larger than 10 MB", batch.Error);
            Assert.Equal(Bedroom, Assert.Single(batch.Images).PublicId);
        }

        [Fact]
        public async Task Upload_NoStorageMessageUsesDefault()
        {
            _storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UploadImageResponseData { Succeeded = false });

            ImageUploadBatch batch = await _manager.UploadAsync(new[] { File("facade.jpg") });

            Assert.Equal(Messages.Property.ImageUploadFailedMessage, batch.Error);
            Assert.Empty(batch.Images);
        }

        [Fact]
        public async Task Upload_ThrowCleansUpFinished()
        {
            _storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), "hallway.jpg", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UploadImageResponseData
                {
                    Succeeded = true,
                    Url = "https://res.cloudinary.com/homehunt-dev/image/upload/v1712345681/homehunt/properties/d90e66.jpg",
                    PublicId = Hallway
                });
            _storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), "terrace.jpg", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new HttpRequestException("Connection reset by peer"));

            await Assert.ThrowsAsync<HttpRequestException>(() => _manager.UploadAsync(new[] { File("hallway.jpg"), File("terrace.jpg") }));

            _storage.Verify(s => s.DeleteAsync(It.Is<IEnumerable<string>>(ids => ids.Single() == Hallway)), Times.Once);
        }

        [Fact]
        public void Arrange_FollowsRequestedOrder()
        {
            List<PropertyImage> kept = new List<PropertyImage> { Image(1, 0, Balcony), Image(2, 1, Kitchen) };
            List<PropertyImage> uploaded = new List<PropertyImage>
            {
                new PropertyImage { PublicId = Bedroom },
                new PropertyImage { PublicId = Hallway }
            };
            List<ImageOrderRequestData> order = new List<ImageOrderRequestData>
            {
                new ImageOrderRequestData { NewImageIndex = 1 },
                new ImageOrderRequestData { ExistingImageId = 2 },
                new ImageOrderRequestData { NewImageIndex = 0 },
                new ImageOrderRequestData { ExistingImageId = 1 }
            };

            List<PropertyImage> result = _manager.Arrange(kept, uploaded, order);

            Assert.Equal(new[] { Hallway, Kitchen, Bedroom, Balcony }, result.Select(i => i.PublicId));
            Assert.Equal(new[] { 0, 1, 2, 3 }, result.Select(i => i.SortOrder));
        }

        [Fact]
        public void Arrange_IgnoresUnknownAndRepeats()
        {
            List<PropertyImage> kept = new List<PropertyImage> { Image(1, 5, Balcony), Image(2, 3, Kitchen) };
            List<PropertyImage> uploaded = new List<PropertyImage> { new PropertyImage { PublicId = Bedroom } };
            List<ImageOrderRequestData> order = new List<ImageOrderRequestData>
            {
                new ImageOrderRequestData { ExistingImageId = 1 },
                new ImageOrderRequestData { ExistingImageId = 1 },
                new ImageOrderRequestData { ExistingImageId = 99 },
                new ImageOrderRequestData { NewImageIndex = 7 },
                new ImageOrderRequestData { NewImageIndex = -1 },
                new ImageOrderRequestData()
            };

            List<PropertyImage> result = _manager.Arrange(kept, uploaded, order);

            Assert.Equal(new[] { Balcony, Kitchen, Bedroom }, result.Select(i => i.PublicId));
        }

        [Fact]
        public void Arrange_NoOrderUsesSortOrder()
        {
            List<PropertyImage> kept = new List<PropertyImage> { Image(2, 1, Kitchen), Image(1, 0, Balcony) };
            List<PropertyImage> uploaded = new List<PropertyImage> { new PropertyImage { PublicId = Bedroom } };

            List<PropertyImage> result = _manager.Arrange(kept, uploaded, new List<ImageOrderRequestData>());

            Assert.Equal(new[] { Balcony, Kitchen, Bedroom }, result.Select(i => i.PublicId));
        }

        [Fact]
        public async Task DeleteFromStorage_SkipsNoPublicId()
        {
            await _manager.DeleteFromStorageAsync(new[]
            {
                new PropertyImage { PublicId = Balcony },
                new PropertyImage { PublicId = null },
                new PropertyImage { PublicId = Kitchen }
            });

            _storage.Verify(s => s.DeleteAsync(It.Is<IEnumerable<string>>(ids => ids.SequenceEqual(new[] { Balcony, Kitchen }))), Times.Once);
        }

        [Fact]
        public async Task DeleteFromStorage_EmptySkipsCall()
        {
            await _manager.DeleteFromStorageAsync(new[] { new PropertyImage { PublicId = null } });
            await _manager.DeleteFromStorageAsync(Array.Empty<PropertyImage>());

            _storage.Verify(s => s.DeleteAsync(It.IsAny<IEnumerable<string>>()), Times.Never);
        }
    }
}
