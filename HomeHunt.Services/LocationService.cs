using AutoMapper;
using AutoMapper.QueryableExtensions;
using HomeHunt.Data;
using HomeHunt.Data.Models;
using Microsoft.EntityFrameworkCore;
using HomeHunt.Service.Data;
using HomeHunt.Service.Data.Locations;
using HomeHunt.Service.Data.Locations.Request;
using HomeHunt.Service.Data.Locations.Response;

namespace HomeHunt.Services
{
    public class LocationService : ILocationService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPropertyImageManager _images;
        private readonly IMapper _mapper;

        public LocationService(ApplicationDbContext context, IPropertyImageManager images, IMapper mapper)
        {
            _context = context;
            _images = images;
            _mapper = mapper;
        }

        public async Task<PagedResponseData<GetAllLocationsResponseData>> GetAllLocationsAsync(int page, int pageSize)
        {
            return await _context.Locations
                .AsNoTracking()
                .OrderBy(l => l.City)
                .ThenBy(l => l.Neighborhood)
                .ProjectTo<GetAllLocationsResponseData>(_mapper.ConfigurationProvider)
                .ToPagedAsync(page, pageSize);
        }

        public async Task<GetLocationDetailsResponseData?> GetLocationDetailsAsync(int id)
        {
            return await _context.Locations
                .AsNoTracking()
                .Where(l => l.Id == id)
                .ProjectTo<GetLocationDetailsResponseData>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<GetCityCountsResponseData>> GetCityCountsAsync()
        {
            return await _context.Properties
                .AsNoTracking()
                .GroupBy(p => p.Location.City)
                .Select(g => new GetCityCountsResponseData
                {
                    City = g.Key,
                    PropertyCount = g.Count()
                })
                .OrderByDescending(c => c.PropertyCount)
                .ThenBy(c => c.City)
                .ToListAsync();
        }

        public async Task<bool> LocationExistsAsync(int id)
        {
            return await _context.Locations
                .AnyAsync(l => l.Id == id);
        }

        public async Task<IEnumerable<GetLocationOptionsResponseData>> GetLocationOptionsAsync()
        {
            return await _context.Locations
                .AsNoTracking()
                .OrderBy(l => l.City)
                .ThenBy(l => l.Neighborhood)
                .ProjectTo<GetLocationOptionsResponseData>(_mapper.ConfigurationProvider)
                .ToListAsync();
        }

        public async Task<IEnumerable<string>> GetCitiesAsync()
        {
            return await _context.Locations
                .AsNoTracking()
                .Select(l => l.City)
                .Distinct()
                .OrderBy(city => city)
                .ToListAsync();
        }

        public async Task<bool> LocationExistsAsync(string city, string neighborhood, int excludeId = 0)
        {
            return await _context.Locations
                .AnyAsync(l => l.City == city && l.Neighborhood == neighborhood && l.Id != excludeId);
        }

        public async Task<string?> GetCityByPostalCodeAsync(string postalCode, int excludeId = 0)
        {
            return await _context.Locations
                .AsNoTracking()
                .Where(l => l.PostalCode == postalCode && l.Id != excludeId)
                .Select(l => l.City)
                .FirstOrDefaultAsync();
        }

        public async Task<GetLocationForEditResponseData?> GetLocationForEditAsync(int id)
        {
            return await _context.Locations
                .AsNoTracking()
                .Where(l => l.Id == id)
                .ProjectTo<GetLocationForEditResponseData>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> DeleteLocationAsync(int id)
        {
            Location? location = await _context.Locations
                .Include(l => l.Properties)
                    .ThenInclude(p => p.Images)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (location == null)
            {
                return false;
            }

            List<PropertyImage> images = location.Properties.SelectMany(p => p.Images).ToList();

            _context.Properties.RemoveRange(location.Properties);
            _context.Locations.Remove(location);
            await _context.SaveChangesAsync();

            await _images.DeleteFromStorageAsync(images);

            return true;
        }

        public async Task<bool> UpdateLocationAsync(int id, SaveLocationRequestData request)
        {
            Location? location = await _context.Locations.FindAsync(id);

            if (location == null)
            {
                return false;
            }

            _mapper.Map(request, location);

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task CreateLocationAsync(SaveLocationRequestData request)
        {
            Location location = _mapper.Map<Location>(request);

            _context.Locations.Add(location);
            await _context.SaveChangesAsync();
        }
    }
}
