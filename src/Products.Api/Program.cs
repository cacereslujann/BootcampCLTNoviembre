using Products.Api.Endpoints;
using Products.Api.ExceptionHandling;
using Products.Application;
using Products.Infrastructure;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;

// Logger de arranque: registra los errores que ocurren antes de que la app termine de iniciar.
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Serilog reemplaza al logging por defecto de .NET.
    builder.Host.UseSerilog((context, services, logger) =>
    {
        logger.ReadFrom.Configuration(context.Configuration)   // niveles desde appsettings / variables de entorno
              .ReadFrom.Services(services)
              .Enrich.FromLogContext()
              .Enrich.WithProperty("Application", "Products.Api")
              .Enrich.WithProperty("Environment", context.HostingEnvironment.EnvironmentName)
              .Enrich.WithProperty("Environment", context.HostingEnvironment.EnvironmentName)
              .Enrich.WithProperty("MachineName", Environment.MachineName)   // ← en Kubernetes es el nombre del pod
              .WriteTo.Console();

        // Envía los logs a Seq solo si hay una URL configurada.
        var seqUrl = context.Configuration["Seq:ServerUrl"];
        if (!string.IsNullOrWhiteSpace(seqUrl))
            logger.WriteTo.Seq(seqUrl);
    });

    builder.Services.AddOpenApi();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    // Composition Root: acá se conectan todas las capas.
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    var app = builder.Build();

    // Un log por cada petición HTTP, con el nivel según el resultado.
    // Va ANTES de UseExceptionHandler para ver el código final (400, 404, 500...).
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} respondió {StatusCode} en {Elapsed:0.0} ms";
        options.GetLevel = (httpContext, elapsed, ex) =>
        {
            if (ex is not null || httpContext.Response.StatusCode >= 500) return LogEventLevel.Error;
            if (httpContext.Response.StatusCode >= 400) return LogEventLevel.Warning;

            var path = httpContext.Request.Path;
            if (path.StartsWithSegments("/scalar") || path.StartsWithSegments("/openapi")) return LogEventLevel.Debug;

            return LogEventLevel.Information;
        };
    });

    app.UseExceptionHandler();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference();
    }

    app.UseHttpsRedirection();
    app.MapProductsEndpoints();

    Log.Information("Iniciando {Application} en entorno {Environment}", "Products.Api", app.Environment.EnvironmentName);
    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "La aplicación terminó inesperadamente durante el arranque");
}
finally
{
    Log.CloseAndFlush(); // envía a Seq los logs pendientes antes de salir
}