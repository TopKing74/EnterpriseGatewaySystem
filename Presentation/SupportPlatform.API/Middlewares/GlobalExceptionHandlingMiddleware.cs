using System.Diagnostics;
using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Entities;

namespace SupportPlatform.API.Middlewares;

public class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

    public GlobalExceptionHandlingMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            _logger.LogError(ex,
                "Unhandled exception: {HttpMethod} {Path} | Message: {Message}",
                context.Request.Method,
                context.Request.Path,
                ex.Message);

            await LogFailedActivityAsync(context, stopwatch.ElapsedMilliseconds, ex);

            await WriteErrorResponseAsync(context, ex);
        }
    }

    private static async Task WriteErrorResponseAsync(HttpContext context, Exception ex)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

        var problem = new
        {
            statusCode = (int)HttpStatusCode.InternalServerError,
            message = "An internal server error occurred. Please try again later.",
            detail = ex.Message
        };

        var json = JsonSerializer.Serialize(problem);
        await context.Response.WriteAsync(json);
    }

    private async Task LogFailedActivityAsync(HttpContext context, long responseTimeMs, Exception ex)
    {
        var httpMethod = context.Request.Method;
        var path = context.Request.Path.ToString();
        var statusCode = (int)HttpStatusCode.InternalServerError;
        var timestamp = DateTime.UtcNow;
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
        catch (Exception persistEx)
        {
            _logger.LogError(persistEx,
                "Failed to persist failed activity log for {HttpMethod} {Path}",
                httpMethod, path);
        }
    }
}
