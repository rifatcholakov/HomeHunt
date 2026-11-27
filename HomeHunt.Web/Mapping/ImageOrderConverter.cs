using AutoMapper;
using HomeHunt.Common;
using HomeHunt.Service.Data.Properties.Request;

namespace HomeHunt.Mapping
{
    public class ImageOrderConverter : ITypeConverter<List<string>, List<ImageOrderRequestData>>
    {
        public List<ImageOrderRequestData> Convert(
            List<string> source,
            List<ImageOrderRequestData> destination,
            ResolutionContext context)
        {
            List<ImageOrderRequestData> order = new List<ImageOrderRequestData>();

            foreach (string token in source)
            {
                if (token.Length < 2 || !int.TryParse(token.AsSpan(1), out int number))
                {
                    continue;
                }

                if (token[0] == ImageOrderTokens.Existing)
                {
                    order.Add(new ImageOrderRequestData { ExistingImageId = number });
                }
                else if (token[0] == ImageOrderTokens.New)
                {
                    order.Add(new ImageOrderRequestData { NewImageIndex = number });
                }
            }

            return order;
        }
    }
}
