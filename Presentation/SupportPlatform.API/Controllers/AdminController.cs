using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportPlatform.Application.DTOs;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Constants;

namespace SupportPlatform.API.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize(Roles = Roles.Admin)]
public class AdminController : ControllerBase
{
    private readonly IAdminDashboardService _adminDashboardService;

    public AdminController(IAdminDashboardService adminDashboardService)
    {
        _adminDashboardService = adminDashboardService;
    }

    [HttpGet("dashboard")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardStatsDto>> GetDashboardStatistics(CancellationToken cancellationToken)
    {
        var stats = await _adminDashboardService.GetDashboardStatisticsAsync(cancellationToken);
        return Ok(stats);
    }

    [HttpGet("analytics")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiUsageStatsDto>> GetApiUsageStatistics(CancellationToken cancellationToken)
    {
        var stats = await _adminDashboardService.GetApiUsageStatisticsAsync(cancellationToken);
        return Ok(stats);
    }

    [HttpGet("activity")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IList<ActivityLogDto>>> GetRecentActivityLogs([FromQuery] int count = 50, CancellationToken cancellationToken = default)
    {
        var logs = await _adminDashboardService.GetRecentActivityLogsAsync(count, cancellationToken);
        return Ok(logs);
    }
}
