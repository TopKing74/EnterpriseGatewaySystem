using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Entities;

namespace SupportPlatform.Persistence.Repositories;

public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
{
    public CategoryRepository(ApplicationDbContext context) : base(context)
    {
    }
}
