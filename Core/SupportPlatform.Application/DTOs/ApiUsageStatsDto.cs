namespace SupportPlatform.Application.DTOs;

public record ApiUsageStatsDto
{
    public long TotalRequests { get; init; }

    public long SuccessfulRequests { get; init; }

    public long FailedRequests { get; init; }

    public double FailureRate { get; init; }

    public double AverageResponseTimeMs { get; init; }

    public double MaxResponseTimeMs { get; init; }

    public double MinResponseTimeMs { get; init; }

    public IList<EndpointStatDto> TopEndpoints { get; init; } = [];

    public IList<HttpMethodStatDto> HttpMethodBreakdown { get; init; } = [];

    public IList<StatusCodeStatDto> StatusCodeBreakdown { get; init; } = [];
}

public record EndpointStatDto
{
    public string Path { get; init; } = string.Empty;

    public string HttpMethod { get; init; } = string.Empty;

    public long RequestCount { get; init; }

    public double AverageResponseTimeMs { get; init; }

    public double FailureRate { get; init; }
}

public record HttpMethodStatDto
{
    public string HttpMethod { get; init; } = string.Empty;

    public long RequestCount { get; init; }

    public double AverageResponseTimeMs { get; init; }
}

public record StatusCodeStatDto
{
    public int StatusCode { get; init; }

    public long RequestCount { get; init; }

    public double Percentage { get; init; }
}
