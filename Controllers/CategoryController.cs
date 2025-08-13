using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DontKnowProjectAPI.Models;
using DontKnowProjectAPI.Data;
using DontKnowProjectAPI.DTOs;

namespace DontKnowProjectAPI.Controller
{
    [ApiController, Route("api/[controller]")]
    public class CategoryController : ControllerBase
    {
        private readonly AppDBContext _context;
        public CategoryController(AppDBContext context)
        {
            _context = context;
        }

        [HttpPost("AddCategory")]

        public async Task<IActionResult> AddCategory(CategoryDTO dto)
        {
            if (await _context.Category.AnyAsync(c => c.CategoryId == dto.CategoryId))
            {
                return NotFound("Category already exits");
            }

            var category = new Category
            {
                CategoryId = dto.CategoryId,
                CategoryName = dto.CategoryName,
                CategoryDescription = dto.CategoryDescription,
                CreateAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsActive = dto.IsActive
            };

            _context.Category.Add(category);
            await _context.SaveChangesAsync();
            return Ok("Updated");

        }

        [HttpDelete("DropCategory")]
        public async Task<IActionResult> DropCategory(int CategoryId)
        {
            var category = await _context.Category.FindAsync(CategoryId);

            if (category == null)
            {
                return NotFound(new { message = "Category not found" });
            }

            _context.Category.Remove(category);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Deleted Successfully" });
        }

        [HttpPut("EditCategory")]
        public async Task<IActionResult> EditCategory(CategoryDTO dto, int CategoryId)
        {
            var category = await _context.Category.FindAsync(CategoryId);
            if (category == null)
            {
                return NotFound("Category not existed");
            }

            category.CategoryName = dto.CategoryName;
            category.CategoryDescription = dto.CategoryDescription;
            category.UpdatedAt = DateTime.UtcNow;
            category.IsActive = dto.IsActive;

            _context.Category.Update(category);
            await _context.SaveChangesAsync();

            return Ok("Updated");
        }
    }
}    