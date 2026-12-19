using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Products.Application.Abstractions.Data;
using Products.Domain.Products;
using Products.Infrastructure.Persistence;
using Products.Infrastructure.ReadModels;

namespace Products.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "BootcampDb";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                $"Falta la cadena de conexión 'ConnectionStrings:{ConnectionStringName}'. " +
                "Configurarla con user-secrets o con la variable de entorno " +
                $"ConnectionStrings__{ConnectionStringName}.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(
            connectionString,
            npgsql => npgsql.EnableRetryOnFailure(maxRetryCount: 3)));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductsReadStore, ProductsReadStore>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}