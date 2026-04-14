// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

using Domain;
using Infrastructure.SqlServer;

namespace Aspire.Tests.Drivers;

public class DatabaseDriver(AppDbContext appDbContext)
{
    public async Task AddUser(User user)
    {
        appDbContext.Users.Add(user);
        await appDbContext.SaveChangesAsync();
    }

    public async Task AddLocation(Location location)
    {
        appDbContext.Locations.Add(location);
        await appDbContext.SaveChangesAsync();
    }
}
