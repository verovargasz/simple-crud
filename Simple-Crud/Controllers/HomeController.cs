using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.Models.entities;

namespace WebApplication1.Controllers;

[Route("api/[controller]")]
[ApiController]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult GetProducts()
    {
        var products = _context.Products
            .Include(i => i.Photos) 
            .ToList();
        return Ok(products);
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetProduct(Guid id)
    {
        var product = _context.Products
            .Include(i => i.Photos)
            .FirstOrDefault(i => i.ProductId == id);
        if (product == null) return NotFound(new { Status = "Error", Message = "Product not found" });
        return Ok(product);
    }

    [HttpPost]
    public IActionResult PostProduct(Product product)
    {
        _context.Products.Add(product);
        _context.SaveChanges();
        return Ok(product);
    }

    [HttpPut("{id:guid}")]
    public IActionResult PutProduct(Guid id,Product product)
    {
        var productToUpdate = _context.Products
            .Include(i => i.Photos)
            .FirstOrDefault(i => i.ProductId == id);
        if (productToUpdate == null)
        {
            var notResponseFound = new
            {
                Status = "Error",
                Message = "Product not found"
            };
            return NotFound(notResponseFound);
        }
        else
        {
            productToUpdate.Name = product.Name;
            productToUpdate.Price = product.Price;
            productToUpdate.Description = product.Description;
            productToUpdate.Active = product.Active;
            productToUpdate.Category = product.Category;

            _context.RemoveRange(productToUpdate.Photos);
            _context.AddRange(product.Photos);
            productToUpdate.Photos = product.Photos;
            
            _context.SaveChanges(); 
            return Ok(productToUpdate);
        }
    }

    [HttpDelete("{id}")]
    public IActionResult DeleteProduct(Guid id)
    {
        var product = _context.Products.Find(id);
        if (product != null)
        {
            _context.Products.Remove(product);
            _context.SaveChanges();
            return Ok(product);
        }
        var notResponseFound = new
            {
                Status = "Error",
                Message = "Product not found"
            };
        return NotFound(notResponseFound);
    }

}