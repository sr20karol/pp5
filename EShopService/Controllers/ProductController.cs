using EShopService.Models;
using Microsoft.AspNetCore.Mvc;

namespace EShopService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductController : ControllerBase
{
    private static readonly List<Product> _products = new();
    private static int _nextId = 1;

    [HttpGet]
    public ActionResult<IEnumerable<Product>> GetAll()
    {
        return Ok(_products.Where(p => !p.Deleted));
    }

    [HttpGet("{id}")]
    public ActionResult<Product> GetById(int id)
    {
        var product = _products.FirstOrDefault(p => p.Id == id && !p.Deleted);
        if (product is null) return NotFound();
        return Ok(product);
    }

    [HttpPost]
    public ActionResult<Product> Create(Product product)
    {
        product.Id = _nextId++;
        product.CreatedAt = DateTime.UtcNow;
        _products.Add(product);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id}")]
    public IActionResult Update(int id, Product updated)
    {
        var existing = _products.FirstOrDefault(p => p.Id == id && !p.Deleted);
        if (existing is null) return NotFound();

        existing.Name = updated.Name;
        existing.Ean = updated.Ean;
        existing.Price = updated.Price;
        existing.Stock = updated.Stock;
        existing.Sku = updated.Sku;
        existing.Category = updated.Category;
        existing.UpdatedAt = DateTime.UtcNow;
        existing.UpdatedBy = updated.UpdatedBy;

        return NoContent();
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(int id)
    {
        var existing = _products.FirstOrDefault(p => p.Id == id && !p.Deleted);
        if (existing is null) return NotFound();

        existing.Deleted = true;
        existing.UpdatedAt = DateTime.UtcNow;
        return NoContent();
    }
}