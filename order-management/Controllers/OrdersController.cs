using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Data;
using OrderManagement.Models;
using OrderManagement.Models.DTOs;
using OrderManagement.Services;
using System.Globalization;
namespace OrderManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly OrderManagementContext _context;
    private readonly ProductCatalogService _productCatalogService;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        OrderManagementContext context,
        ProductCatalogService productCatalogService,
        ILogger<OrdersController> logger)
    {
        _context = context;
        _productCatalogService = productCatalogService;
        _logger = logger;
    }

    [HttpPost]
public async Task<ActionResult<OrderDto>> CreateOrder([FromBody] CreateOrderDto createOrderDto)
{
    _logger.LogInformation("Received order creation request: {@OrderDto}", createOrderDto);

    var userEmail = User.Claims.FirstOrDefault(c => c.Type == "email_address")?.Value;
    if (string.IsNullOrEmpty(userEmail))
    {
        _logger.LogWarning("No email address found in claims");
        return Unauthorized();
    }

    // Validate all products exist and prices match
    foreach (var item in createOrderDto.Items)
    {
        _logger.LogInformation(
            "Validating product {ProductId} with price {Price} (Type: {PriceType})",
            item.ProductId,
            item.UnitPrice,
            item.UnitPrice.GetType());
            
        var product = await _productCatalogService.GetProductAsync(item.ProductId);
        if (product == null)
        {
            _logger.LogWarning("Product {ProductId} not found", item.ProductId);
            return BadRequest($"Product with ID {item.ProductId} not found");
        }
        
        // Convert both prices to strings with exact precision for comparison
        var expectedPrice = product.Price.ToString("F2", CultureInfo.InvariantCulture);
        var actualPrice = item.UnitPrice.ToString("F2", CultureInfo.InvariantCulture);
        
        _logger.LogInformation(
            "Comparing prices for product {ProductId}:\n" +
            "Expected: {ExpectedPrice} ({ExpectedType})\n" +
            "Actual: {ActualPrice} ({ActualType})\n" +
            "String comparison: {AreEqual}",
            item.ProductId,
            expectedPrice,
            product.Price.GetType(),
            actualPrice,
            item.UnitPrice.GetType(),
            expectedPrice == actualPrice);
            
        if (expectedPrice != actualPrice)
        {
            _logger.LogWarning(
                "Price mismatch for product {ProductId}:\n" +
                "Expected: {ExpectedPrice}\n" +
                "Got: {ActualPrice}",
                item.ProductId,
                expectedPrice,
                actualPrice);
            return BadRequest($"Price mismatch for product {item.ProductId}. Expected: {expectedPrice}, Got: {actualPrice}");
        }
    }

    var order = new Order
    {
        EmailAddress = userEmail,
        Status = "Pending",
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
        TotalAmount = createOrderDto.Items.Sum(i => i.Quantity * i.UnitPrice),
        Items = createOrderDto.Items.Select(i => new OrderItem
        {
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice
        }).ToList(),
        ShippingAddress = new ShippingAddress
        {
            Street = createOrderDto.ShippingAddress.Street,
            City = createOrderDto.ShippingAddress.City,
            State = createOrderDto.ShippingAddress.State,
            ZipCode = createOrderDto.ShippingAddress.ZipCode,
            Country = createOrderDto.ShippingAddress.Country
        }
    };

    _context.Orders.Add(order);
    await _context.SaveChangesAsync();

    return CreatedAtAction(
        nameof(GetOrder),
        new { id = order.Id },
        new OrderDto
        {
            Id = order.Id,
            EmailAddress = order.EmailAddress,
            TotalAmount = order.TotalAmount,
            Status = order.Status,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,
            Items = order.Items.Select(i => new OrderItemDto
            {
                Id = i.Id,
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList(),
            ShippingAddress = new ShippingAddressDto
            {
                Street = order.ShippingAddress.Street,
                City = order.ShippingAddress.City,
                State = order.ShippingAddress.State,
                ZipCode = order.ShippingAddress.ZipCode,
                Country = order.ShippingAddress.Country
            }
        });
}

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderDto>> GetOrder(int id)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .Include(o => o.ShippingAddress)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound();

        // Only allow users to see their own orders
        var userEmail = User.Claims.FirstOrDefault(c => c.Type == "email_address")?.Value;
        if (string.IsNullOrEmpty(userEmail) || order.EmailAddress != userEmail)
            return Unauthorized();

        return new OrderDto
        {
            Id = order.Id,
            EmailAddress = order.EmailAddress,
            TotalAmount = order.TotalAmount,
            Status = order.Status,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,
            Items = order.Items.Select(i => new OrderItemDto
            {
                Id = i.Id,
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList(),
            ShippingAddress = new ShippingAddressDto
            {
                Street = order.ShippingAddress.Street,
                City = order.ShippingAddress.City,
                State = order.ShippingAddress.State,
                ZipCode = order.ShippingAddress.ZipCode,
                Country = order.ShippingAddress.Country
            }
        };
    }
}