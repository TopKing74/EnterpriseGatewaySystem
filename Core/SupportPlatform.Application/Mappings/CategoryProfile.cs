using AutoMapper;
using SupportPlatform.Application.DTOs;
using SupportPlatform.Domain.Entities;

namespace SupportPlatform.Application.Mappings;

public class CategoryProfile : Profile
{
    public CategoryProfile()
    {
        CreateMap<Category, CategoryDto>()
            .ForMember(dest => dest.ProductCount, opt => opt.MapFrom(src => src.Products.Count));
    }
}
