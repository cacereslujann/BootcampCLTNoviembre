using FluentValidation;
using Microsoft.Extensions.Logging;   // ←
using Products.Application.Abstractions.Messaging;
using Products.Domain.Products;

namespace Products.Application.Products.Commands.CreateProduct;

public sealed record CreateProductCommand(string Name, string? Description, decimal Price, int Stock)
    : ICommand<ProductResponse>;

internal sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Name).ValidName();
        RuleFor(x => x.Description).ValidDescription();
        RuleFor(x => x.Price).ValidPrice();
        RuleFor(x => x.Stock).ValidStock();
    }
}

internal sealed class CreateProductCommandHandler(
    IProductRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<CreateProductCommandHandler> logger)   // ←
    : ICommandHandler<CreateProductCommand, ProductResponse>
{
    public async Task<ProductResponse> Handle(CreateProductCommand command, CancellationToken ct)
    {
        await repository.EnsureUniqueNameAsync(command.Name, excludeId: null, ct);

        var product = Product.Create(
            command.Name, command.Description, command.Price, command.Stock,
            timeProvider.GetUtcNow().UtcDateTime);

        repository.Add(product);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Producto creado {ProductId} {ProductName} con stock {Stock} y precio {Price}",
            product.Id, product.Name, product.Stock, product.Price);   // ←

        return product.ToResponse();
    }
}