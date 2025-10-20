using System.Net.Http.Headers;

namespace OrderManagement.Services;

public class AuthenticatedHttpClientFactory
{
    private readonly Auth0Service _auth0Service;
    private readonly IHttpClientFactory _httpClientFactory;

    public AuthenticatedHttpClientFactory(Auth0Service auth0Service, IHttpClientFactory httpClientFactory)
    {
        _auth0Service = auth0Service;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<HttpClient> CreateClientAsync()
    {
        var client = _httpClientFactory.CreateClient();
        var token = await _auth0Service.GetM2MTokenAsync();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}