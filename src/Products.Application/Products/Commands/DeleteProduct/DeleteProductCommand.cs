using Microsoft.Extensions.Logging; 
using Products.Application.Abstractions.Messaging;
using Products.Application.Common;
using Products.Domain.Products;

namespace Products.Application.Products.Commands.DeleteProduct;

public sealed record DeleteProductCommand(int Id) : ICommand<Unit>;

internal sealed class DeleteProductCommandHandler(
    IProductRepository repository,
    IUnitOfWork unitOfWork,
    ILogger<DeleteProductCommandHandler> logger)  
    : ICommandHandler<DeleteProductCommand, Unit>
{
    public async Task<Unit> Handle(DeleteProductCommand command, CancellationToken ct)
    {
        var product = await repository.GetByIdAsync(command.Id, ct) ?? throw NotFoundException.Product(command.Id);

        repository.Remove(product);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Producto eliminado {ProductId} {ProductName}",
            product.Id, product.Name);  

        return Unit.Value;
    }
}