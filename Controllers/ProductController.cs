using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DontKnowProjectAPI.Models;
using DontKnowProjectAPI.Data;
using DontKnowProjectAPI.DTOs;

namespace DontKnowProjectAPI.Controller
{
    [ApiController, Route("api/[controller]")]
    public class ProductController : ControllerBase
    {
        private readonly AppDBContext _context;
        public ProductController(AppDBContext context)
        {
            _context = context;
        }

        [HttpPost("AddProduct")]

        public async Task<IActionResult> FillAddress(ProductDTO dto)
        {

            var product = new Product
            {
                ProductId = dto.ProductId,
                CategoryId = dto.CategoryId,
                ProductName = dto.ProductName,
                ProductDescription = dto.ProductDescription,
                ProductPrice = dto.ProductPrice,
                Stock = dto.Stock,
                CreatedAt = DateTime.UtcNow,
                UpDatedAt = DateTime.UtcNow,
                IsActive = dto.IsActive

            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            return Ok("Updated");
        }

        [HttpDelete("DropProduct")]
        public async Task<IActionResult> DeleteProduct(int ProductId)
        {
            var product = await _context.Products.FindAsync(ProductId);
            if (product == null)
            {
                return NotFound(new { message = "Product not found" });
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return Ok("Product deleted");

        }

        [HttpPut("EditProduct")]
        public async Task<IActionResult> EditProduct(int ProductId, Product dto)
        {
            var product = await _context.Products.FindAsync(ProductId);
            if (product == null)
            {
                return NotFound(new { message = "Product not found" });
            }

            product.ProductId = dto.ProductId;
            product.CategoryId = dto.CategoryId;
            product.ProductName = dto.ProductName;
            product.ProductDescription = dto.ProductDescription;
            product.ProductPrice = dto.ProductPrice;
            product.Stock = dto.Stock;
            product.UpDatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok("Updated Complete"); 

        }
    }
}    