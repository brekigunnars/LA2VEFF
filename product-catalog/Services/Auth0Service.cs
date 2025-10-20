using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProductCatalog.Services;

public class Auth0Service
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public Auth0Service(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<string> GetM2MTokenAsync()
    {
        var tokenRequest = new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _configuration["Auth0:M2M:ClientId"],
            ["client_secret"] = _configuration["Auth0:M2M:ClientSecret"],
            ["audience"] = _configuration["Auth0:Audience"]
        };

        var response = await _httpClient.PostAsync(
            $"https://{_configuration["Auth0:Domain"]}/oauth/token",
            new FormUrlEncodedContent(tokenRequest)
        );

        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        var token = JsonSerializer.Deserialize<TokenResponse>(content);
        return token.AccessToken;
    }

    private class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;
    }
}