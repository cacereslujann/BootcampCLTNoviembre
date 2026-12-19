using Products.Application.Products;

namespace Products.Application.Abstractions.Data;

public interface IProductsReadStore
{
    Task<ProductResponse?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <param name="search">Filtro opcional por nombre (contiene, sin distinguir mayúsculas).</param>
    Task<IReadOnlyList<ProductResponse>> ListAsync(string? search, CancellationToken ct = default);
}