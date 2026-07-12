using System.Linq.Expressions;
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SupportPlatform.Application.Common;
using SupportPlatform.Application.DTOs;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Constants;
using SupportPlatform.Domain.Entities;
using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Infrastructure.Services;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IMapper _mapper;

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IMapper mapper)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _mapper = mapper;
    }

    public async Task<PaginatedResult<UserDto>> GetUsersAsync(UserQueryParametersDto parameters, CancellationToken cancellationToken = default)
    {
        var pageNumber = parameters.PageNumber < 1 ? 1 : parameters.PageNumber;
        var pageSize = parameters.PageSize < 1 ? 10 : parameters.PageSize;
        if (pageSize > 100)
            pageSize = 100;

        var query = _userManager.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.SearchTerm))
        {
            var term = parameters.SearchTerm.Trim().ToLowerInvariant();
            query = query.Where(u =>
                (u.FullName != null && u.FullName.ToLower().Contains(term)) ||
                (u.Email != null && u.Email.ToLower().Contains(term)) ||
                (u.UserName != null && u.UserName.ToLower().Contains(term)));
        }

        if (parameters.AccountStatus.HasValue)
        {
            query = query.Where(u => u.AccountStatus == parameters.AccountStatus.Value);
        }

        query = ApplySorting(query, parameters.SortBy, parameters.SortDescending);

        var totalCount = await query.CountAsync(cancellationToken);

        var users = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var userDtos = new List<UserDto>();
        foreach (var user in users)
        {
            var dto = _mapper.Map<UserDto>(user);
            dto = dto with { Roles = (await _userManager.GetRolesAsync(user)).ToList() };
            userDtos.Add(dto);
        }

        return new PaginatedResult<UserDto>
        {
            Items = userDtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<UserDto?> GetUserByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return null;
        }

        var dto = _mapper.Map<UserDto>(user);
        dto = dto with { Roles = (await _userManager.GetRolesAsync(user)).ToList() };
        return dto;
    }

    public async Task<UserDto> CreateUserAsync(CreateUserDto dto, CancellationToken cancellationToken = default)
    {
        var existingUser = await _userManager.FindByEmailAsync(dto.Email);
        if (existingUser is not null)
        {
            throw new InvalidOperationException("A user with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FullName = dto.FullName,
            AccountStatus = AccountStatus.Active,
            RegistrationDate = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, dto.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"User creation failed: {errors}");
        }

        var rolesToAssign = dto.Roles.Count > 0 ? dto.Roles.ToList() : new List<string> { Roles.User };

        foreach (var role in rolesToAssign.Distinct())
        {
            if (await _roleManager.RoleExistsAsync(role))
            {
                await _userManager.AddToRoleAsync(user, role);
            }
        }

        var resultDto = _mapper.Map<UserDto>(user);
        resultDto = resultDto with { Roles = rolesToAssign };
        return resultDto;
    }

    public async Task<UserDto?> UpdateUserAsync(string id, UpdateUserDto dto, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(dto.FullName))
        {
            user.FullName = dto.FullName;
        }

        if (!string.IsNullOrWhiteSpace(dto.Email))
        {
            var normalizedEmail = _userManager.NormalizeEmail(dto.Email);
            if (await _userManager.FindByEmailAsync(normalizedEmail) is { } existing && existing.Id != user.Id)
            {
                throw new InvalidOperationException("The email is already in use by another account.");
            }

            user.Email = dto.Email;
            user.UserName = dto.Email;
        }

        if (dto.AccountStatus.HasValue)
        {
            user.AccountStatus = dto.AccountStatus.Value;
        }

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            var errors = string.Join(", ", updateResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"User update failed: {errors}");
        }

        if (dto.Roles.Count > 0)
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Count > 0)
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
            }

            foreach (var role in dto.Roles.Distinct())
            {
                if (await _roleManager.RoleExistsAsync(role))
                {
                    await _userManager.AddToRoleAsync(user, role);
                }
            }
        }

        var resultDto = _mapper.Map<UserDto>(user);
        resultDto = resultDto with { Roles = (await _userManager.GetRolesAsync(user)).ToList() };
        return resultDto;
    }

    public async Task<bool> DeleteUserAsync(string id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return false;
        }

        var result = await _userManager.DeleteAsync(user);
        return result.Succeeded;
    }

    public async Task<bool> SuspendUserAsync(string id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return false;
        }

        if (user.AccountStatus == AccountStatus.Suspended)
        {
            return true;
        }

        user.AccountStatus = AccountStatus.Suspended;
        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded;
    }

    private static IQueryable<ApplicationUser> ApplySorting(IQueryable<ApplicationUser> query, string? sortBy, bool descending)
    {
        if (string.IsNullOrWhiteSpace(sortBy))
        {
            return query.OrderByDescending(u => u.RegistrationDate);
        }

        Expression<Func<ApplicationUser, object>> keySelector = sortBy.ToLowerInvariant() switch
        {
            "fullname" => u => u.FullName,
            "email" => u => u.Email!,
            "username" => u => u.UserName!,
            "registrationdate" => u => u.RegistrationDate,
            _ => u => u.RegistrationDate
        };

        return descending
            ? query.OrderByDescending(keySelector)
            : query.OrderBy(keySelector);
    }
}
