namespace OrderManagement.Models;

public class ShippingAddress
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public Order Order { get; set; } = null!;
}