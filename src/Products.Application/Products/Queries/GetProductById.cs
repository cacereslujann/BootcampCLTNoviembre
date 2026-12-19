using Products.Application.Abstractions.Data;
using Products.Application.Abstractions.Messaging;
using Products.Application.Common;

namespace Products.Application.Products.Queries;

public sealed record GetProductByIdQuery(int Id) : IQuery<ProductResponse>;

internal sealed class GetProductByIdQueryHandler(IProductsReadStore readStore)
    : IQueryHandler<GetProductByIdQuery, ProductResponse>
{
    public async Task<ProductResponse> Handle(GetProductByIdQuery query, CancellationToken ct)
        => await readStore.GetByIdAsync(query.Id, ct) ?? throw NotFoundException.Product(query.Id);
}