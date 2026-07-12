using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SupportPlatform.Application.Common;
using SupportPlatform.Application.DTOs;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Enums;
using SupportPlatform.Infrastructure.Caching;
using SupportPlatform.IntegrationTests.Infrastructure;
using SupportPlatform.Persistence;
using Xunit;
using Xunit.Abstractions;

namespace SupportPlatform.IntegrationTests.Tests;

[Collection("Integration")]
[TestCaseOrderer("SupportPlatform.IntegrationTests.Infrastructure.PriorityOrderer", "SupportPlatform.IntegrationTests")]
public sealed class EndToEndJourneyTests
{
    private const string BaseUrl = "/api/v1";
    private const string UserPassword = "P@ssw0rd!123";

    private readonly IntegrationTestFixture _fixture;
    private readonly ITestOutputHelper _output;

    public EndToEndJourneyTests(IntegrationTestFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
        _fixture.Output = output;
    }

    private void Step(string area, string step, bool condition, string detail = "")
    {
        _fixture.Record(area, step, condition, detail);
        Assert.True(condition, $"{area} > {step}" + (string.IsNullOrWhiteSpace(detail) ? string.Empty : $" :: {detail}"));
    }

    [Fact]
    [Priority(1)]
    public async Task T1_Auth_And_Validation()
    {
        const string area = "1. Auth & Validation";
        var stamp = Guid.NewGuid().ToString("N")[..8];
        var userEmail = $"user_{stamp}@test.com";
        var adminEmail = $"admin_{stamp}@test.com";

        _output.WriteLine("=== T1: Auth & Validation ===");

        var invalidRegister = new RegisterDto
        {
            FullName = "",
            Email = "not-an-email",
            Password = "weak",
            ConfirmPassword = "mismatch"
        };

        var (invalidStatus, _) = await _fixture.Client.SendAsync<AuthResponseDto>(
            HttpMethod.Post, $"{BaseUrl}/auth/register", invalidRegister);

        Step(area, "Invalid registration rejected by FluentValidation (HTTP 400)",
            invalidStatus == HttpStatusCode.BadRequest, $"Status={invalidStatus}");

        var validUser = new RegisterDto
        {
            FullName = "Test User",
            Email = userEmail,
            Password = UserPassword,
            ConfirmPassword = UserPassword
        };

        var (registerStatus, registerBody) = await _fixture.Client.SendAsync<AuthResponseDto>(
            HttpMethod.Post, $"{BaseUrl}/auth/register", validUser);

        Step(area, "Valid User registered (HTTP 200 + JWT issued)",
            registerStatus == HttpStatusCode.OK && !string.IsNullOrWhiteSpace(registerBody?.Token),
            $"Status={registerStatus}, Token={(registerBody?.Token is null ? "null" : "present")}");

        Step(area, "Refresh token issued on registration",
            !string.IsNullOrWhiteSpace(registerBody?.RefreshToken),
            $"RefreshToken={(registerBody?.RefreshToken is null ? "null" : "present")}");

        var loginDto = new LoginDto { Email = userEmail, Password = UserPassword };
        var (userLoginStatus, userLoginBody) = await _fixture.Client.SendAsync<AuthResponseDto>(
            HttpMethod.Post, $"{BaseUrl}/auth/login", loginDto);

        Step(area, "User login returns JWT access token",
            userLoginStatus == HttpStatusCode.OK && !string.IsNullOrWhiteSpace(userLoginBody?.Token),
            $"Status={userLoginStatus}");

        _fixture.State.UserEmail = userEmail;
        _fixture.State.UserPassword = UserPassword;
        _fixture.State.UserAccessToken = userLoginBody!.Token;
        _fixture.State.UserRefreshToken = userLoginBody.RefreshToken;

        var seededAdminLogin = new LoginDto
        {
            Email = "admin@supportplatform.com",
            Password = "Admin@123456"
        };

        var (seededAdminStatus, seededAdminBody) = await _fixture.Client.SendAsync<AuthResponseDto>(
            HttpMethod.Post, $"{BaseUrl}/auth/login", seededAdminLogin);

        Step(area, "Seeded Admin login (bootstrap)",
            seededAdminStatus == HttpStatusCode.OK && !string.IsNullOrWhiteSpace(seededAdminBody?.Token),
            $"Status={seededAdminStatus}");

        var newAdmin = new CreateUserDto
        {
            FullName = "Test Admin",
            Email = adminEmail,
            Password = UserPassword,
            ConfirmPassword = UserPassword,
            Roles = new List<string> { "Admin" }
        };

        var (createAdminStatus, createdAdmin) = await _fixture.Client.SendAsync<UserDto>(
            HttpMethod.Post, $"{BaseUrl}/users", newAdmin, seededAdminBody!.Token);

        Step(area, "Valid Admin registered via admin endpoint (HTTP 201, Admin role)",
            createAdminStatus == HttpStatusCode.Created && createdAdmin?.Roles.Contains("Admin") == true,
            $"Status={createAdminStatus}, Roles={string.Join(",", createdAdmin?.Roles ?? Array.Empty<string>())}");

        var newAdminLogin = new LoginDto { Email = adminEmail, Password = UserPassword };
        var (adminLoginStatus, adminLoginBody) = await _fixture.Client.SendAsync<AuthResponseDto>(
            HttpMethod.Post, $"{BaseUrl}/auth/login", newAdminLogin);

        Step(area, "Admin login returns JWT access + refresh token",
            adminLoginStatus == HttpStatusCode.OK
            && !string.IsNullOrWhiteSpace(adminLoginBody?.Token)
            && !string.IsNullOrWhiteSpace(adminLoginBody?.RefreshToken),
            $"Status={adminLoginStatus}");

        _fixture.State.AdminEmail = adminEmail;
        _fixture.State.AdminPassword = UserPassword;
        _fixture.State.AdminAccessToken = adminLoginBody!.Token;
        _fixture.State.AdminRefreshToken = adminLoginBody.RefreshToken;

        var (protectedNoToken, _) = await _fixture.Client.SendAsync<object>(
            HttpMethod.Get, $"{BaseUrl}/categories", bearerToken: null);

        Step(area, "Protected endpoint enforces JWT (401 without token)",
            protectedNoToken == HttpStatusCode.Unauthorized, $"Status={protectedNoToken}");
    }

    [Fact]
    [Priority(2)]
    public async Task T2_Caching_And_Products()
    {
        const string area = "2. Caching & Products/Categories";
        _output.WriteLine("=== T2: Caching & Products/Categories ===");

        var adminToken = _fixture.State.AdminAccessToken;
        var stamp = Guid.NewGuid().ToString("N")[..8];
        var categoryName = $"Electronics_{stamp}";
        var productCode = $"PROD-{stamp}";
        const decimal originalPrice = 99.99m;

        var category = new CreateCategoryDto { Name = categoryName };
        var (catStatus, catBody) = await _fixture.Client.SendAsync<CategoryDto>(
            HttpMethod.Post, $"{BaseUrl}/categories", category, adminToken);

        Step(area, "Admin creates Category (HTTP 201)",
            catStatus == HttpStatusCode.Created && catBody?.Id != Guid.Empty,
            $"Status={catStatus}, Id={catBody?.Id}");
        _fixture.State.CategoryId = catBody!.Id;
        _fixture.State.CategoryName = categoryName;

        var product = new CreateProductDto
        {
            Name = "Integration Test Laptop",
            Code = productCode,
            Price = originalPrice,
            StockQuantity = 100,
            CategoryId = _fixture.State.CategoryId
        };

        var (prodStatus, prodBody) = await _fixture.Client.SendAsync<ProductDto>(
            HttpMethod.Post, $"{BaseUrl}/products", product, adminToken);

        Step(area, "Admin creates Product (HTTP 201)",
            prodStatus == HttpStatusCode.Created && prodBody?.Id != Guid.Empty,
            $"Status={prodStatus}, Id={prodBody?.Id}");
        _fixture.State.ProductId = prodBody!.Id;
        _fixture.State.ProductCode = productCode;
        _fixture.State.InitialStock = 100;

        var (firstByIdStatus, firstById) = await _fixture.Client.SendAsync<ProductDto>(
            HttpMethod.Get, $"{BaseUrl}/products/{_fixture.State.ProductId}", bearerToken: adminToken);

        Step(area, "First fetch by id populates cache (price = 99.99)",
            firstByIdStatus == HttpStatusCode.OK && firstById?.Price == originalPrice,
            $"Status={firstByIdStatus}, Price={firstById?.Price}");

        var (firstListStatus, firstList) = await _fixture.Client.SendAsync<PaginatedResult<ProductDto>>(
            HttpMethod.Get, $"{BaseUrl}/products", bearerToken: adminToken);

        Step(area, "First fetch of product list returns created product",
            firstListStatus == HttpStatusCode.OK && firstList?.Items.Any(p => p.Id == _fixture.State.ProductId) == true,
            $"Status={firstListStatus}, TotalCount={firstList?.TotalCount}");

        await ModifyProductPriceDirectlyAsync(_fixture.State.ProductId, 50.00m);

        var (cachedByIdStatus, cachedById) = await _fixture.Client.SendAsync<ProductDto>(
            HttpMethod.Get, $"{BaseUrl}/products/{_fixture.State.ProductId}", bearerToken: adminToken);

        Step(area, "Cache-Aside (by-id): second fetch returns cached price (99.99), not DB value (50)",
            cachedByIdStatus == HttpStatusCode.OK && cachedById?.Price == originalPrice,
            $"CachedPrice={cachedById?.Price}, DBPrice=50");

        var (cachedListStatus, cachedList) = await _fixture.Client.SendAsync<PaginatedResult<ProductDto>>(
            HttpMethod.Get, $"{BaseUrl}/products", bearerToken: adminToken);

        var cachedListItem = cachedList?.Items.FirstOrDefault(p => p.Id == _fixture.State.ProductId);
        Step(area, "Cache-Aside (list): second list fetch returns cached price (99.99)",
            cachedListStatus == HttpStatusCode.OK && cachedListItem?.Price == originalPrice,
            $"CachedListPrice={cachedListItem?.Price}, DBPrice=50");

        const decimal updatedPrice = 79.99m;
        var update = new UpdateProductDto
        {
            Name = "Integration Test Laptop",
            Code = productCode,
            Price = updatedPrice
        };
        var (updateStatus, updatedProduct) = await _fixture.Client.SendAsync<ProductDto>(
            HttpMethod.Put, $"{BaseUrl}/products/{_fixture.State.ProductId}", update, adminToken);

        Step(area, "Admin updates product price (HTTP 200, price = 79.99)",
            updateStatus == HttpStatusCode.OK && updatedProduct?.Price == updatedPrice,
            $"Status={updateStatus}, Price={updatedProduct?.Price}");

        var cacheKey = CacheKeys.ProductById(_fixture.State.ProductId);
        var cleared = await IsCacheNullAsync<ProductDto>(cacheKey);

        Step(area, "Cache invalidation clears the ProductById cache key",
            cleared, $"Key={cacheKey}");

        var (refetchStatus, refetched) = await _fixture.Client.SendAsync<ProductDto>(
            HttpMethod.Get, $"{BaseUrl}/products/{_fixture.State.ProductId}", bearerToken: adminToken);

        Step(area, "After invalidation, fetch returns fresh DB value (79.99)",
            refetchStatus == HttpStatusCode.OK && refetched?.Price == updatedPrice,
            $"Status={refetchStatus}, Price={refetched?.Price}");

        _fixture.State.ProductPrice = updatedPrice;
    }

    [Fact]
    [Priority(3)]
    public async Task T3_Orders_And_Stock()
    {
        const string area = "3. Orders & Stock Transaction";
        _output.WriteLine("=== T3: Orders & Stock Transaction ===");

        var userToken = _fixture.State.UserAccessToken;
        var productId = _fixture.State.ProductId;
        var unitPrice = _fixture.State.ProductPrice;
        const int orderQty = 2;
        var expectedTotal = Math.Round(unitPrice * orderQty, 2);

        var order = new CreateOrderDto
        {
            Items = new List<CreateOrderItemDto>
            {
                new() { ProductId = productId, Quantity = orderQty }
            }
        };

        var (orderStatus, orderBody) = await _fixture.Client.SendAsync<OrderDto>(
            HttpMethod.Post, $"{BaseUrl}/orders", order, userToken);

        Step(area, "User places order (HTTP 201)",
            orderStatus == HttpStatusCode.Created && orderBody?.Id != Guid.Empty,
            $"Status={orderStatus}, OrderId={orderBody?.Id}");

        Step(area, "TotalAmount computed correctly (price x qty) via DB transaction",
            orderBody?.TotalAmount == expectedTotal,
            $"TotalAmount={orderBody?.TotalAmount}, Expected={expectedTotal}");

        _fixture.State.OrderId = orderBody!.Id;
        _fixture.State.OrderedQuantity = orderQty;
        _fixture.State.ExpectedTotal = expectedTotal;

        var stockAfterOrder = await GetProductStockAsync(productId);
        var expectedStock = _fixture.State.InitialStock - orderQty;

        Step(area, "StockQuantity dynamically deducted inside transaction",
            stockAfterOrder == expectedStock,
            $"StockAfter={stockAfterOrder}, Expected={expectedStock}");

        var overOrder = new CreateOrderDto
        {
            Items = new List<CreateOrderItemDto>
            {
                new() { ProductId = productId, Quantity = 5000 }
            }
        };

        var (overStatus, _) = await _fixture.Client.SendAsync<OrderDto>(
            HttpMethod.Post, $"{BaseUrl}/orders", overOrder, userToken);

        Step(area, "Insufficient stock dynamically rejected (request fails)",
            (int)overStatus >= 400, $"Status={overStatus}");

        var stockAfterRejected = await GetProductStockAsync(productId);
        Step(area, "Stock unchanged after rejected over-order (transaction rolled back)",
            stockAfterRejected == expectedStock,
            $"StockAfterRejected={stockAfterRejected}, Expected={expectedStock}");
    }

    [Fact]
    [Priority(4)]
    public async Task T4_Notifications_And_BackgroundWorker()
    {
        const string area = "4. Notifications & Background Worker";
        _output.WriteLine("=== T4: Notifications & Background Worker ===");

        var userToken = _fixture.State.UserAccessToken;

        var (notifStatus, notifList) = await _fixture.Client.SendAsync<PaginatedResult<NotificationDto>>(
            HttpMethod.Get, $"{BaseUrl}/notifications?pageSize=50", bearerToken: userToken);

        var unprocessed = notifList?.Items.FirstOrDefault(n => !n.IsProcessed);

        Step(area, "Order creation inserted a notification with IsProcessed = false",
            notifStatus == HttpStatusCode.OK && unprocessed is not null,
            $"Status={notifStatus}, UnprocessedFound={unprocessed is not null}");

        _fixture.State.NotificationId = unprocessed!.Id;

        var processedCount = await SimulateBackgroundWorkerAsync();
        _output.WriteLine($"Simulated worker processed {processedCount} notification(s).");

        Step(area, "EnterpriseBackgroundWorker simulated: pending notifications picked up",
            processedCount >= 1, $"ProcessedCount={processedCount}");

        var (verifyStatus, verifyNotif) = await _fixture.Client.SendAsync<NotificationDto>(
            HttpMethod.Get, $"{BaseUrl}/notifications/{_fixture.State.NotificationId}", bearerToken: userToken);

        Step(area, "Worker marked notification IsProcessed = true",
            verifyStatus == HttpStatusCode.OK && verifyNotif?.IsProcessed == true,
            $"Status={verifyStatus}, IsProcessed={verifyNotif?.IsProcessed}");
    }

    [Fact]
    [Priority(5)]
    public async Task T5_Monitoring_And_Dashboard()
    {
        const string area = "5. Monitoring & Dashboard";
        _output.WriteLine("=== T5: Monitoring & Dashboard ===");

        var adminToken = _fixture.State.AdminAccessToken;
        var userToken = _fixture.State.UserAccessToken;

        var (failStatus, _) = await _fixture.Client.SendAsync<ProductDto>(
            HttpMethod.Get, $"{BaseUrl}/products/{Guid.NewGuid()}", bearerToken: userToken);

        Step(area, "Generated a failed request (404) to exercise logging middleware",
            failStatus == HttpStatusCode.NotFound, $"Status={failStatus}");

        var (dashboardStatus, dashboard) = await _fixture.Client.SendAsync<DashboardStatsDto>(
            HttpMethod.Get, $"{BaseUrl}/admin/dashboard", bearerToken: adminToken);

        Step(area, "Admin Dashboard returns aggregated statistics (HTTP 200)",
            dashboardStatus == HttpStatusCode.OK && dashboard is not null,
            $"Status={dashboardStatus}");

        Step(area, "Dashboard reflects created orders/products/notifications",
            dashboard!.TotalOrders >= 1 && dashboard.TotalProducts >= 1 && dashboard.TotalNotifications >= 1,
            $"Orders={dashboard.TotalOrders}, Products={dashboard.TotalProducts}, Notifications={dashboard.TotalNotifications}, Pending={dashboard.PendingOrders}");

        var (analyticsStatus, analytics) = await _fixture.Client.SendAsync<ApiUsageStatsDto>(
            HttpMethod.Get, $"{BaseUrl}/admin/analytics", bearerToken: adminToken);

        Step(area, "ApiUsageStats recorded by ApiLoggingMiddleware (TotalRequests > 0)",
            analyticsStatus == HttpStatusCode.OK && analytics is not null && analytics.TotalRequests > 0,
            $"Status={analyticsStatus}, TotalRequests={analytics?.TotalRequests}");

        Step(area, "Failed requests captured with response times in milliseconds",
            analytics!.FailedRequests > 0 && analytics.AverageResponseTimeMs >= 0
            && analytics.MaxResponseTimeMs >= analytics.MinResponseTimeMs,
            $"Failed={analytics.FailedRequests}, AvgMs={analytics.AverageResponseTimeMs:0.##}, MaxMs={analytics.MaxResponseTimeMs:0.##}, MinMs={analytics.MinResponseTimeMs:0.##}");

        var (activityStatus, activityLogs) = await _fixture.Client.SendAsync<List<ActivityLogDto>>(
            HttpMethod.Get, $"{BaseUrl}/admin/activity?count=50", bearerToken: adminToken);

        Step(area, "ActivityLogs table populated by middleware (HTTP 200, non-empty)",
            activityStatus == HttpStatusCode.OK && activityLogs is not null && activityLogs.Count > 0,
            $"Status={activityStatus}, LogCount={activityLogs?.Count ?? 0}");

        var failedLog = activityLogs!.FirstOrDefault(l => l.StatusCode >= 400);
        Step(area, "ActivityLogs recorded failed requests with ResponseTimeMs",
            failedLog is not null && failedLog.ResponseTimeMs >= 0,
            $"FailedLog StatusCode={failedLog?.StatusCode}, Path={failedLog?.Path}, ResponseTimeMs={failedLog?.ResponseTimeMs}");

        var okLog = activityLogs!.FirstOrDefault(l => l.StatusCode < 400);
        Step(area, "ActivityLogs recorded successful requests with ResponseTimeMs",
            okLog is not null && okLog.ResponseTimeMs >= 0,
            $"OkLog StatusCode={okLog?.StatusCode}, ResponseTimeMs={okLog?.ResponseTimeMs}");
    }

    private async Task ModifyProductPriceDirectlyAsync(Guid productId, decimal price)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var product = await db.Products.FirstAsync(p => p.Id == productId);
        product.Price = price;
        await db.SaveChangesAsync();
    }

    private async Task<int> GetProductStockAsync(Guid productId)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var product = await db.Products.AsNoTracking().FirstAsync(p => p.Id == productId);
        return product.StockQuantity;
    }

    private async Task<bool> IsCacheNullAsync<T>(string cacheKey)
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var cache = scope.ServiceProvider.GetRequiredService<ICacheService>();
        var value = await cache.GetAsync<T>(cacheKey);
        return value is null;
    }

    private async Task<int> SimulateBackgroundWorkerAsync()
    {
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var pending = (await unitOfWork.Notifications.FindAsync(n => !n.IsProcessed))
            .Take(50)
            .ToList();

        foreach (var notification in pending)
        {
            notification.IsProcessed = true;
            unitOfWork.Notifications.Update(notification);
        }

        await unitOfWork.SaveChangesAsync();
        return pending.Count;
    }
}
