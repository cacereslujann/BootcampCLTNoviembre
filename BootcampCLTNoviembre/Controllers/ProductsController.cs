using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using BootcampCLTNoviembre.Models;

namespace BootcampCLTNoviembre.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/products")]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public class ProductsController : Controller
    {
        private static readonly List<Product> Products =
        [
            new(1, "Notebook", "Notebook para desarrollo", 1200.00m, 10),
            new(2, "Mouse", "Mouse inalámbrico", 25.50m, 30)
        ];

        private static int _nextId = 2;

        [HttpGet]
        [ProducesResponseType<IEnumerable<Product>>(StatusCodes.Status200OK)]
        public ActionResult<IEnumerable<Product>> GetAll()
        {
            return Ok(Products);
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType<Product>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<Product> GetById(int id)
        {
            var product = Products.FirstOrDefault(product => product.Id == id);
            return product is null ? NotFound() : Ok(product);
        }

        // POST
        [HttpPost]
        [ProducesResponseType<Product>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public ActionResult<Product> Create(CreateProductRequest request)
        {
            var product = new Product(
                ++_nextId, 
                request.Name, 
                request.Description, 
                request.Price, 
                request.Stock);
            Products.Add(product);
            return CreatedAtAction(nameof(GetById), new { id = product.Id, version = "1.0" }, product);
        }

        // PUT
        [HttpPut("{id:int}")]
        [ProducesResponseType<Product>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<Product> Update(int id, UpdateProductRequest request)
        {
            var index = Products.FindIndex(product => product.Id == id);
            if (index == -1)
                return NotFound();

            var updated = new Product(id, request.Name, request.Description, request.Price, request.Stock);
            Products[index] = updated;
            return Ok(updated);
        }

        // PATCH
        [HttpPatch("{id:int}")]
        [ProducesResponseType<Product>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<Product> Patch(int id, PatchProductRequest request)
        {
            if (request is { Name: null, Description: null, Price: null, Stock: null })
            {
                ModelState.AddModelError(nameof(request), "Debe enviar al menos un campo para modificar.");
                return ValidationProblem(ModelState);
            }

            var index = Products.FindIndex(product => product.Id == id);
            if (index == -1)
                return NotFound();

            var current = Products[index];
            var updated = current with
            {
                Name = request.Name ?? current.Name,
                Description = request.Description ?? current.Description,
                Price = request.Price ?? current.Price,
                Stock = request.Stock ?? current.Stock
            };

            Products[index] = updated;
            return Ok(updated);
        }

        // DELETE
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Delete(int id)
        {
            var removed = Products.RemoveAll(product => product.Id == id);
            return removed == 0 ? NotFound() : NoContent();
        }
        public sealed record Product(
        int Id,
        string Name,
        string? Description,
        decimal Price,
        int Stock);
    }
}