using Microsoft.EntityFrameworkCore;
using SupportPlatform.API.Extensions;
using SupportPlatform.Infrastructure.BackgroundJobs;
using SupportPlatform.Persistence.Seeding;

var builder = WebApplication.CreateBuilder(args);

// --- Service Registration ---

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSupportPlatformInfrastructure(builder.Configuration);
builder.Services.AddSupportPlatformJwtAuthentication(builder.Configuration);
builder.Services.AddSupportPlatformCors(builder.Configuration);
builder.Services.AddSupportPlatformApiVersioning();
builder.Services.AddSupportPlatformRateLimiting(builder.Configuration);
builder.Services.AddSupportPlatformHealthChecks();
builder.Services.AddSupportPlatformSwagger();

builder.Services.AddHostedService<EnterpriseBackgroundWorker>();

var app = builder.Build();

// --- Database Seeding ---
using (var scope = app.Services.CreateScope())
{
    var serviceProvider = scope.ServiceProvider;
    try
    {
        var context = serviceProvider.GetRequiredService<SupportPlatform.Persistence.ApplicationDbContext>();
        await context.Database.MigrateAsync();
        var userManager = serviceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<SupportPlatform.Domain.Entities.ApplicationUser>>();
        var roleManager = serviceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.RoleManager<Microsoft.AspNetCore.Identity.IdentityRole>>();
        var logger = serviceProvider.GetService<Microsoft.Extensions.Logging.ILogger<Program>>();
        await DbSeeder.SeedAsync(context, userManager, roleManager, logger);
    }
    catch (Exception ex)
    {
        var seedLogger = serviceProvider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Program>>();
        seedLogger.LogError(ex, "An error occurred while seeding the database.");
    }
}

// --- HTTP Pipeline Middleware (order matters) ---

app.UseGlobalExceptionHandling();
app.UseSecurityHeaders();
app.UseApiLogging();

app.UseHttpsRedirection();

app.UseCors("SupportPlatformCorsPolicy");

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapSupportPlatformHealthEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseSupportPlatformSwagger();
}

app.Run();

public partial class Program { }
