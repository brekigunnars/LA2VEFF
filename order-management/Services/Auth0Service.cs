using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace OrderManagement.Services;

public class Auth0Service
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<Auth0Service> _logger;

    public Auth0Service(
        HttpClient httpClient, 
        IConfiguration configuration,
        ILogger<Auth0Service> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string> GetM2MTokenAsync()
    {
        try
        {
            var domain = _configuration["Auth0:Domain"] ?? 
                throw new InvalidOperationException("Auth0:Domain not configured");
            var clientId = _configuration["Auth0:M2M:ClientId"] ?? 
                throw new InvalidOperationException("Auth0:M2M:ClientId not configured");
            var clientSecret = _configuration["Auth0:M2M:ClientSecret"] ?? 
                throw new InvalidOperationException("Auth0:M2M:ClientSecret not configured");
            var audience = _configuration["Auth0:Audience"] ?? 
                throw new InvalidOperationException("Auth0:Audience not configured");

            var tokenRequest = new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["audience"] = audience
            };

            _logger.LogInformation("Requesting M2M token for domain: {Domain}, audience: {Audience}, clientId: {ClientId}", 
                domain, audience, clientId);

            var response = await _httpClient.PostAsync(
                $"https://{domain}/oauth/token",
                new FormUrlEncodedContent(tokenRequest)
            );

            var content = await response.Content.ReadAsStringAsync();
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Failed to get M2M token. Status: {Status}, Response: {Content}", 
                    response.StatusCode, content);
                throw new HttpRequestException($"Failed to get M2M token: {content}");
            }

            var token = JsonSerializer.Deserialize<TokenResponse>(content);
            return token?.AccessToken ?? throw new InvalidOperationException("Token response was null");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting M2M token");
            throw;
        }
    }

    private class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;
    }
}