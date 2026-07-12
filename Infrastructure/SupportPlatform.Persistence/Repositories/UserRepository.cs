using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Entities;

namespace SupportPlatform.Persistence.Repositories;

public class UserRepository : GenericRepository<ApplicationUser>, IUserRepository
{
    public UserRepository(ApplicationDbContext context) : base(context)
    {
    }
}
