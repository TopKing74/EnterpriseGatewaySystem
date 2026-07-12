using System.Diagnostics;
using System.Security.Claims;
using Microsoft.Extensions.Logging;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Entities;

namespace SupportPlatform.API.Middlewares;

public class ApiLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiLoggingMiddleware> _logger;

    public ApiLoggingMiddleware(RequestDelegate next, ILogger<ApiLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        var originalResponseBodyStream = context.Response.Body;
        using var responseBodyMemoryStream = new MemoryStream();
        context.Response.Body = responseBodyMemoryStream;

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            try
            {
                responseBodyMemoryStream.Position = 0;
                await responseBodyMemoryStream.CopyToAsync(originalResponseBodyStream);
                context.Response.Body = originalResponseBodyStream;
            }
            catch
            {
                context.Response.Body = originalResponseBodyStream;
            }

            await LogActivityAsync(context, stopwatch.ElapsedMilliseconds);
        }
    }

    private async Task LogActivityAsync(HttpContext context, long responseTimeMs)
    {
        var httpMethod = context.Request.Method;
        var path = context.Request.Path.ToString();
        var statusCode = context.Response.StatusCode;
        var userEmail = "Anonymous";
        string? userId = null;

        if (context.User.Identity?.IsAuthenticated == true)
        {
            userEmail = context.User.FindFirstValue(ClaimTypes.Email)
                ?? context.User.FindFirstValue("email")
                ?? "Anonymous";

            userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? context.User.FindFirstValue("sub")
                ?? string.Empty;
        }

        var timestamp = DateTime.UtcNow;

        if (statusCode >= 500)
        {
            _logger.LogError("Request failed: {HttpMethod} {Path} responded {StatusCode} in {ResponseTimeMs}ms | User: {UserEmail}",
                httpMethod, path, statusCode, responseTimeMs, userEmail);
        }
        else if (statusCode >= 400)
        {
            _logger.LogWarning("Request completed with error: {HttpMethod} {Path} responded {StatusCode} in {ResponseTimeMs}ms | User: {UserEmail}",
                httpMethod, path, statusCode, responseTimeMs, userEmail);
        }
        else
        {
            _logger.LogInformation("Request: {HttpMethod} {Path} responded {StatusCode} in {ResponseTimeMs}ms | User: {UserEmail}",
                httpMethod, path, statusCode, responseTimeMs, userEmail);
        }

        try
        {
            var unitOfWork = context.RequestServices.GetRequiredService<IUnitOfWork>();

            var activityLog = new ActivityLog
            {
                Id = Guid.NewGuid(),
                HttpMethod = httpMethod,
                Path = path,
                StatusCode = statusCode,
                ResponseTimeMs = responseTimeMs,
                Timestamp = timestamp,
                UserEmail = userEmail,
                UserId = userId
            };

            await unitOfWork.ActivityLogs.AddAsync(activityLog);
            await unitOfWork.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist activity log for {HttpMethod} {Path}", httpMethod, path);
        }
    }
}
