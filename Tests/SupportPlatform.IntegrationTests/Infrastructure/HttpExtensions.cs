using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SupportPlatform.IntegrationTests.Infrastructure;

public static class HttpExtensions
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static async Task<(HttpStatusCode StatusCode, T? Body)> SendAsync<T>(
        this HttpClient client,
        HttpMethod method,
        string requestUri,
        object? body = null,
        string? bearerToken = null,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(method, requestUri);

        if (body is not null)
        {
            request.Content = new StringContent(
                JsonSerializer.Serialize(body, JsonOptions),
                Encoding.UTF8,
                "application/json");
        }

        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        using var response = await client.SendAsync(request, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        T? result = default;
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                result = JsonSerializer.Deserialize<T>(json, JsonOptions);
            }
            catch (JsonException)
            {
            }
        }

        return (response.StatusCode, result);
    }

    public static async Task<(HttpStatusCode StatusCode, string Raw)> SendRawAsync(
        this HttpClient client,
        HttpMethod method,
        string requestUri,
        object? body = null,
        string? bearerToken = null,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(method, requestUri);

        if (body is not null)
        {
            request.Content = new StringContent(
                JsonSerializer.Serialize(body, JsonOptions),
                Encoding.UTF8,
                "application/json");
        }

        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        using var response = await client.SendAsync(request, cancellationToken);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        return (response.StatusCode, raw);
    }
}
