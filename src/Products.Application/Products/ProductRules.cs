using Products.Domain;
using Products.Domain.Products;

namespace Products.Application.Products;

internal static class ProductRules
{
    public static async Task EnsureUniqueNameAsync(
        this IProductRepository repository, string name, int? excludeId, CancellationToken ct)
    {
        var nombre = name.Trim();
        if (await repository.ExistsByNameAsync(nombre, excludeId, ct))
            throw new DomainException($"Ya existe un producto con el nombre '{nombre}'.");
    }
}