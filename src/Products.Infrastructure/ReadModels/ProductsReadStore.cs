using Microsoft.EntityFrameworkCore;
using Products.Application.Abstractions.Data;
using Products.Application.Products;
using Products.Infrastructure.Persistence;

namespace Products.Infrastructure.ReadModels;
internal sealed class ProductsReadStore(AppDbContext db) : IProductsReadStore
{
    public Task<ProductResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        => db.Products.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductResponse(p.Id, p.Name, p.Description, p.Price, p.Stock, p.CreatedAt, p.UpdatedAt))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ProductResponse>> ListAsync(string? search, CancellationToken ct = default)
    {
        var query = db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term));
        }

        return await query
            .OrderBy(p => p.Id)
            .Select(p => new ProductResponse(p.Id, p.Name, p.Description, p.Price, p.Stock, p.CreatedAt, p.UpdatedAt))
            .ToListAsync(ct);
    }
}