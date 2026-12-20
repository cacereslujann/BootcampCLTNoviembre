using FluentValidation;
using Microsoft.Extensions.Logging;   // ←
using Products.Application.Abstractions.Messaging;
using Products.Application.Common;
using Products.Domain.Products;

namespace Products.Application.Products.Commands.UpdateProduct;
public sealed record UpdateProductCommand(int Id, string Name, string? Description, decimal Price, int Stock)
    : ICommand<ProductResponse>;

internal sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Name).ValidName();
        RuleFor(x => x.Description).ValidDescription();
        RuleFor(x => x.Price).ValidPrice();
        RuleFor(x => x.Stock).ValidStock();
    }
}

internal sealed class UpdateProductCommandHandler(
    IProductRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<UpdateProductCommandHandler> logger)   // ←
    : ICommandHandler<UpdateProductCommand, ProductResponse>
{
    public async Task<ProductResponse> Handle(UpdateProductCommand command, CancellationToken ct)
    {
        var product = await repository.GetByIdAsync(command.Id, ct) ?? throw NotFoundException.Product(command.Id);

        await repository.EnsureUniqueNameAsync(command.Name, excludeId: product.Id, ct);

        product.Update(command.Name, command.Description, command.Price, command.Stock,
            timeProvider.GetUtcNow().UtcDateTime);

        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Producto actualizado {ProductId} {ProductName}",
            product.Id, product.Name);   // ←

        return product.ToResponse();
    }
}