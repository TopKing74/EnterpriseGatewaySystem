using AutoMapper;
using SupportPlatform.Application.DTOs;
using SupportPlatform.Domain.Entities;

namespace SupportPlatform.Application.Mappings;

public class NotificationProfile : Profile
{
    public NotificationProfile()
    {
        CreateMap<Notification, NotificationDto>()
            .ForMember(dest => dest.UserFullName,
                opt => opt.MapFrom(src => src.User != null ? src.User.FullName : string.Empty));

        CreateMap<CreateNotificationDto, Notification>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Timestamp, opt => opt.MapFrom(_ => DateTime.UtcNow))
            .ForMember(dest => dest.IsProcessed, opt => opt.MapFrom(_ => false))
            .ForMember(dest => dest.User, opt => opt.Ignore());
    }
}
