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

        [HttpGet("GetProduct")]
        public async Task<IActionResult> GetProducts()
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}";

            int? userId = null;
            var claim = User.FindFirst("UserId");
            if (claim != null && int.TryParse(claim.Value, out var uid))
                userId = uid;

            IQueryable<int> favIds = Enumerable.Empty<int>().AsQueryable();
            if (userId.HasValue)
            {
                favIds = _context.Set<Favorite>()
                    .AsNoTracking()
                    .Where(f => f.UserId == userId.Value)
                    .Select(f => f.ProductId);
            }

            var products = await _context.Products
                .AsNoTracking()
                .Select(p => new
                {
                    p.ProductId,
                    p.ProductName,
                    p.ProductBrand,
                    p.ProductPrice,
                    p.ProductDescription,
                    p.CategoryId,
                    p.ProductHeadText,
                    p.Stock,
                    PrimaryImageUrl = _context.ProductImageBlobs
                    .Where(i => i.ProductId == p.ProductId)
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.SortOrder)
                    .Select(i => $"{baseUrl}/api/products/{p.ProductId}/images-blob/{i.Id}?v={i.CreatedAt.Ticks}")
                    .FirstOrDefault(),
                    IsFavourite = userId.HasValue && favIds.Contains(p.ProductId)
                })
            .ToListAsync();
            return Ok(products);
        }


        /// <summary>
        /// ค้นหาสินค้าจากชื่อ (partial match) แบบมีหน้า
        /// GET /api/Products/Search?q=xxx&page=1&pageSize=24
        /// </summary>
        [HttpGet("Search")]
        public async Task<IActionResult> Search([FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 24)
        {
            q = (q ?? "").Trim();
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 24;

            var baseUrl = $"{Request.Scheme}://{Request.Host}";  // 👈 เพิ่มบรรทัดนี้

            var query = _context.Products.AsNoTracking().AsQueryable();
            if (!string.IsNullOrEmpty(q))
                query = query.Where(p => p.ProductName.ToLower().Contains(q.ToLower()));

            var total = await query.CountAsync();

            var items = await query
                .OrderBy(p => p.ProductName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new
                {
                    productId = p.ProductId,
                    productName = p.ProductName,
                    productDescription = p.ProductDescription,
                    productPrice = p.ProductPrice,
                    primaryImageUrl = _context.ProductImageBlobs
                        .Where(i => i.ProductId == p.ProductId)
                        .OrderByDescending(i => i.IsPrimary)
                        .ThenBy(i => i.SortOrder)
                        .Select(i => $"{baseUrl}/api/products/{p.ProductId}/images-blob/{i.Id}?v={i.CreatedAt.Ticks}")
                        .FirstOrDefault(),
                    stock = p.Stock
                })
                .ToListAsync();

            return Ok(new { total, page, pageSize, items });
        }

        /// <summary>
        /// suggest รายชื่อสินค้า (เอาไปแสดงดรอปดาวน์ใต้ช่อง search)
        /// GET /api/Products/Suggest?q=xxx
        /// </summary>
        [HttpGet("Suggest")]
        public async Task<IActionResult> Suggest([FromQuery] string q, [FromQuery] int take = 8)
        {
            if (string.IsNullOrWhiteSpace(q))
                return Ok(Array.Empty<string>());

            q = q.Trim().ToLower();

            var names = await _context.Products
                .Where(p => p.ProductName.ToLower().Contains(q))
                .OrderBy(p => p.ProductName)
                .Select(p => p.ProductName)
                .Distinct()
                .Take(Math.Clamp(take, 1, 20))
                .ToListAsync();

            return Ok(names);
        }

    }
}