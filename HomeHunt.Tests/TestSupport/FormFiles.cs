using Microsoft.AspNetCore.Http;

namespace HomeHunt.Tests.TestSupport
{
    public static class FormFiles
    {
        public static IFormFile Create(string fileName, byte[] content)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "files", fileName);
        }

        public static IFormFile WithLength(string fileName, byte[] content, long length)
        {
            return new FormFile(new MemoryStream(content), 0, length, "files", fileName);
        }
    }
}
