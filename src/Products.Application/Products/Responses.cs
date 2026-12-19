using Products.Domain.Products;

namespace Products.Application.Products;

public record ProductResponse(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int Stock,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

internal static class ProductMappings
{
    public static ProductResponse ToResponse(this Product p)
        => new(p.Id, p.Name, p.Description, p.Price, p.Stock, p.CreatedAt, p.UpdatedAt);
}