using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.SqlServer.Repositories;

public class LocationRepository(AppDbContext dbContext) : ILocationRepository
{
    public async Task<bool> IsHealthy()
    {
        return await dbContext.Database.CanConnectAsync();
    }

    public async Task<Location?> GetLocationByName(string location)
    {
        return await dbContext.Locations
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Name == location);
    }

    public async Task<Location?> GetLocationById(int id)
    {
        return await dbContext.Locations
            .FirstOrDefaultAsync(l => l.Id == id);
    }

    public async Task<bool> UpdateLocation(Location location)
    {
        dbContext.Locations.Update(location);
        await dbContext.SaveChangesAsync();
        return true;
    }
}