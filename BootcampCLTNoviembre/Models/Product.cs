using System.ComponentModel.DataAnnotations;

namespace BootcampCLTNoviembre.Models;

public sealed record Product(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int Stock);

public sealed record CreateProductRequest(
    [Required, StringLength(150)] string Name,
    [StringLength(500)] string? Description,
    [Range(0.0, double.MaxValue, ErrorMessage = "El precio no puede ser negativo.")] decimal Price,
    [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")] int Stock);

public sealed record UpdateProductRequest(
    [Required, StringLength(150)] string Name,
    [StringLength(500)] string? Description,
    [Range(0.0, double.MaxValue, ErrorMessage = "El precio no puede ser negativo.")] decimal Price,
    [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")] int Stock);

public sealed record PatchProductRequest(
    [StringLength(150, MinimumLength = 1)] string? Name,
    [StringLength(500)] string? Description,
    [Range(0.0, double.MaxValue, ErrorMessage = "El precio no puede ser negativo.")] decimal? Price,
    [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")] int? Stock);

