namespace SupportPlatform.Application.DTOs;

public record ReportDto
{
    public string ReportType { get; init; } = string.Empty;

    public DateTime GeneratedAt { get; init; } = DateTime.UtcNow;

    public IList<ReportGroupDto> Groups { get; init; } = [];
}

public record ReportGroupDto
{
    public string Key { get; init; } = string.Empty;

    public long Count { get; init; }

    public decimal TotalValue { get; init; }

    public double AverageValue { get; init; }

    public IDictionary<string, object> ExtraMetrics { get; init; } = new Dictionary<string, object>();
}

public record ActivityLogDto
{
    public Guid Id { get; init; }

    public string HttpMethod { get; init; } = string.Empty;

    public string Path { get; init; } = string.Empty;

    public int StatusCode { get; init; }

    public long ResponseTimeMs { get; init; }

    public DateTime Timestamp { get; init; }

    public string UserEmail { get; init; } = string.Empty;

    public string UserId { get; init; } = string.Empty;
}
