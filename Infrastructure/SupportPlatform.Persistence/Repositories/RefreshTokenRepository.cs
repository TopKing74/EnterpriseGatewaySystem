using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Entities;

namespace SupportPlatform.Persistence.Repositories;

public class RefreshTokenRepository : GenericRepository<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(ApplicationDbContext context) : base(context)
    {
    }
}
