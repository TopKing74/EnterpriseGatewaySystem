using SupportPlatform.Application.DTOs;

namespace SupportPlatform.Application.Interfaces;

public interface IReportService
{
    Task<ReportDto> GetOrderReportAsync(CancellationToken cancellationToken = default);

    Task<ReportDto> GetProductReportAsync(CancellationToken cancellationToken = default);

    Task<ReportDto> GetUserReportAsync(CancellationToken cancellationToken = default);
}
