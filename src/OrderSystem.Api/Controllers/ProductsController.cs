using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderSystem.Contracts;
using OrderSystem.Data.Models;
using OrderSystem.Messaging;

namespace OrderSystem.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly OnlineOrderDbContext _context;
    private readonly IMessagePublisher _publisher;

    public ProductsController(OnlineOrderDbContext context, IMessagePublisher publisher)
    {
        _context = context;
        _publisher = publisher;
    }

    //Listing products
    [HttpGet]
    public async Task<IActionResult> GetProducts()
    {
        var products = await _context.Products
            .OrderBy(p => p.ProductId)
            .Select(p => new
            {
                productId = p.ProductId,
                productName = p.ProductName,
                currentPrice = p.CurrentPrice,
                stock = p.Stock
            })
            .ToListAsync();

        return Ok(new { products });
    }

    //Creating a product
    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ProductName) || request.CurrentPrice < 0 || request.Stock < 0)
        {
            return BadRequest(new { error = "productName is required; currentPrice and stock must be >= 0" });
        }

        var product = new Product
        {
            ProductName = request.ProductName,
            CurrentPrice = request.CurrentPrice,
            Stock = request.Stock
        };

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        return StatusCode(201, new { productId = product.ProductId });
    }

    //Update product
    [HttpPut("{productId}")]
    public async Task<IActionResult> UpdateProduct(int productId, [FromBody] UpdateProductRequest request)
    {
        var product = await _context.Products.FindAsync(productId);
        if (product == null)
        {
            return NotFound(new { error = $"Product {productId} not found" });
        }

        if (string.IsNullOrWhiteSpace(request.ProductName) || request.CurrentPrice < 0 ||
            (request.Stock.HasValue && request.Stock < 0))
        {
            return BadRequest(new { error = "productName is required; currentPrice and stock must be >= 0" });
        }


        product.ProductName = request.ProductName;
        product.CurrentPrice = request.CurrentPrice;
        if (request.Stock.HasValue)
        {
            product.Stock = request.Stock.Value;
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            productId = product.ProductId,
            productName = product.ProductName,
            currentPrice = product.CurrentPrice,
            stock = product.Stock
        });
    }

    //Add stock
    [HttpPost("{productId}/stock")]
    public async Task<IActionResult> AddStock(int productId, [FromBody] AddStockRequest request)
    {
        var product = await _context.Products.FindAsync(productId);
        if (product == null)
        {
            return NotFound(new { error = $"Product {productId} not found" });
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { error = "amount must be greater than 0" });
        }

        
        await _publisher.PublishAsync(new ProductRenewed(
            MessageId: Guid.NewGuid(),
            ProductId: productId,
            Amount: request.Amount));

        return StatusCode(202, new { productId });
    }
}

public record CreateProductRequest(string ProductName, decimal CurrentPrice, int Stock);
public record UpdateProductRequest(string ProductName, decimal CurrentPrice, int? Stock);
public record AddStockRequest(int Amount);
