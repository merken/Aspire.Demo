using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.SqlServer.Repositories;

public class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public async Task<bool> IsHealthy()
    {
        return await dbContext.Database.CanConnectAsync();
    }

    public async Task<User?> GetUserByUsername(string username)
    {
        return await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == username);
    }
}