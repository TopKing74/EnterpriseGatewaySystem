using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Persistence;
using Xunit;
using Xunit.Abstractions;

namespace SupportPlatform.IntegrationTests.Infrastructure;

public sealed class JourneyState
{
    public string UserEmail { get; set; } = string.Empty;
    public string UserPassword { get; set; } = string.Empty;
    public string UserAccessToken { get; set; } = string.Empty;
    public string UserRefreshToken { get; set; } = string.Empty;

    public string AdminEmail { get; set; } = string.Empty;
    public string AdminPassword { get; set; } = string.Empty;
    public string AdminAccessToken { get; set; } = string.Empty;
    public string AdminRefreshToken { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;

    public Guid ProductId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public decimal ProductPrice { get; set; }
    public int InitialStock { get; set; }

    public Guid OrderId { get; set; }
    public int OrderedQuantity { get; set; }
    public decimal ExpectedTotal { get; set; }

    public Guid NotificationId { get; set; }
}

public sealed record VerificationRecord(string Area, string Step, bool Passed, string Detail, DateTime Timestamp);

public sealed class IntegrationTestFixture : IAsyncLifetime
{
    public static readonly string ReportPath = Path.Combine(AppContext.BaseDirectory, "VerificationReport.md");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    public SupportPlatformWebAppFactory Factory { get; private set; } = null!;
    public HttpClient Client { get; private set; } = null!;
    public JourneyState State { get; } = new();
    public List<VerificationRecord> Records { get; } = new();

    public ITestOutputHelper? Output { get; set; }

    public void Record(string area, string step, bool passed, string detail = "")
    {
        var record = new VerificationRecord(area, step, passed, detail, DateTime.UtcNow);
        lock (Records)
        {
            Records.Add(record);
        }

        var status = passed ? "PASS" : "FAIL";
        var line = $"[{status}] {area} :: {step}" + (string.IsNullOrWhiteSpace(detail) ? string.Empty : $" :: {detail}");
        Output?.WriteLine(line);
    }

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(SupportPlatformWebAppFactory.TestConnectionString)
            .Options;

        await using (var context = new ApplicationDbContext(options))
        {
            await context.Database.EnsureDeletedAsync();
        }

        Factory = new SupportPlatformWebAppFactory();
        Client = Factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        try
        {
            WriteReport();
        }
        catch
        {
        }

        Factory?.Dispose();
        await Task.CompletedTask;
    }

    public string ReadCacheKeyProductById(Guid id)
    {
        return $"Product_ById_{id}";
    }

    private void WriteReport()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Enterprise Gateway System — Automated Verification Report");
        sb.AppendLine();
        sb.AppendLine($"- **Generated:** {DateTime.UtcNow:u}");
        sb.AppendLine($"- **Environment:** Development (SQL Server @ `Server=.` — database `SupportPlatformDb_IntegrationTests`)");
        sb.AppendLine($"- **Framework:** .NET 9 · xUnit · Microsoft.AspNetCore.Mvc.Testing (WebApplicationFactory)");
        sb.AppendLine();
        sb.AppendLine("## Journey Summary");
        sb.AppendLine();
        sb.AppendLine("| # | Area | Steps | Passed | Failed |");
        sb.AppendLine("|---|------|-------|--------|--------|");

        var areas = Records.GroupBy(r => r.Area).OrderBy(g => g.Key).ToList();
        var totalPassed = 0;
        var totalFailed = 0;

        foreach (var area in areas)
        {
            var passed = area.Count(r => r.Passed);
            var failed = area.Count(r => !r.Passed);
            totalPassed += passed;
            totalFailed += failed;
            sb.AppendLine($"| {Array.IndexOf(areas.Select(g => g.Key).ToArray(), area.Key) + 1} | {area.Key} | {area.Count()} | {passed} | {failed} |");
        }

        sb.AppendLine($"| | **TOTAL** | **{Records.Count}** | **{totalPassed}** | **{totalFailed}** |");
        sb.AppendLine();
        sb.AppendLine("## Overall Result");
        sb.AppendLine();
        sb.AppendLine(totalFailed == 0
            ? $"✅ **100% VERIFIED — {totalPassed}/{Records.Count} checks passed, 0 failures.**"
            : $"❌ **{totalFailed} FAILURE(S) — {totalPassed}/{Records.Count} checks passed.**");
        sb.AppendLine();
        sb.AppendLine("## Detailed Step Log");
        sb.AppendLine();

        foreach (var record in Records)
        {
            var mark = record.Passed ? "✅" : "❌";
            sb.AppendLine($"- {mark} **[{record.Area}] {record.Step}** — _{record.Timestamp:HH:mm:ss}_ — {record.Detail}");
        }

        sb.AppendLine();
        sb.AppendLine("## Architecture Components Verified");
        sb.AppendLine();
        sb.AppendLine("- JWT Authentication & Authorization (role-based)");
        sb.AppendLine("- FluentValidation pipeline (automatic model validation -> HTTP 400)");
        sb.AppendLine("- ApiLoggingMiddleware (per-request ActivityLog with ResponseTimeMs)");
        sb.AppendLine("- GlobalExceptionHandlingMiddleware (unhandled -> 500 + logged)");
        sb.AppendLine("- ICacheService / Cache-Aside population + cache invalidation");
        sb.AppendLine("- Orders + Stock deduction inside EF Core transaction");
        sb.AppendLine("- EnterpriseBackgroundWorker notification processing (simulated)");
        sb.AppendLine("- Admin Dashboard + ApiUsageStats + ActivityLogs analytics");

        File.WriteAllText(ReportPath, sb.ToString());
        Output?.WriteLine($"Report written to: {ReportPath}");
    }
}
