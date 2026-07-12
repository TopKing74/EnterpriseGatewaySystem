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
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("orders")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReportDto>> GetOrderReport(CancellationToken cancellationToken)
    {
        var report = await _reportService.GetOrderReportAsync(cancellationToken);
        return Ok(report);
    }

    [HttpGet("products")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReportDto>> GetProductReport(CancellationToken cancellationToken)
    {
        var report = await _reportService.GetProductReportAsync(cancellationToken);
        return Ok(report);
    }

    [HttpGet("users")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReportDto>> GetUserReport(CancellationToken cancellationToken)
    {
        var report = await _reportService.GetUserReportAsync(cancellationToken);
        return Ok(report);
    }
}
