using SupportPlatform.Application.Common;
using SupportPlatform.Application.DTOs;

namespace SupportPlatform.Application.Interfaces;

public interface IUserService
{
    Task<PaginatedResult<UserDto>> GetUsersAsync(UserQueryParametersDto parameters, CancellationToken cancellationToken = default);

    Task<UserDto?> GetUserByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<UserDto> CreateUserAsync(CreateUserDto dto, CancellationToken cancellationToken = default);

    Task<UserDto?> UpdateUserAsync(string id, UpdateUserDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeleteUserAsync(string id, CancellationToken cancellationToken = default);

    Task<bool> SuspendUserAsync(string id, CancellationToken cancellationToken = default);
}
