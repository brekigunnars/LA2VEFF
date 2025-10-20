using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace OrderManagement.Services;

public class ProductCatalogService
{
    private readonly AuthenticatedHttpClientFactory _clientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ProductCatalogService> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ProductCatalogService(
        AuthenticatedHttpClientFactory clientFactory,
        IConfiguration configuration,
        ILogger<ProductCatalogService> logger)
    {
        _clientFactory = clientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<ProductDto?> GetProductAsync(int productId)
    {
        try 
        {
            var client = await _clientFactory.CreateClientAsync();
            var url = $"http://product-catalog:8080/api/products/{productId}";
            
            _logger.LogInformation("Requesting product from URL: {Url}", url);
            
            var response = await client.GetAsync(url);
            var content = await response.Content.ReadAsStringAsync();
            
            _logger.LogInformation(
                "Product Catalog Response:\nStatus: {Status}\nContent: {Content}",
                response.StatusCode,
                content);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Failed to get product {ProductId}. Status: {Status}, Response: {Content}",
                    productId,
                    response.StatusCode,
                    content);
                return null;
            }

            var product = JsonSerializer.Deserialize<ProductDto>(content, JsonOptions);
            
            _logger.LogInformation(
                "Deserialized product:\nId: {Id}\nName: {Name}\nPrice: {Price} ({PriceType})\nRaw JSON: {Json}",
                product?.Id,
                product?.Name,
                product?.Price,
                product?.Price.GetType(),
                content);
                
            return product;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting product {ProductId}",
                productId);
            return null;
        }
    }

    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int CategoryId { get; set; }

        public override string ToString()
        {
            return $"ProductDto {{ Id = {Id}, Name = {Name}, Price = {Price}, CategoryId = {CategoryId} }}";
        }
    }
}