using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DontKnowProjectAPI.Models;
using DontKnowProjectAPI.Data;
using DontKnowProjectAPI.DTOs;
using Microsoft.AspNetCore.Authorization;


namespace DontKnowProjectAPI.Controller
{
    [Authorize]
    [ApiController, Route("api/[controller]")]

    public class FavouriteController : ControllerBase
    {
        private readonly AppDBContext _context;

        public FavouriteController(AppDBContext context)
        {
            _context = context;
        }

        [Authorize]
        [HttpPost("AddFavourite")]
        public async Task<IActionResult> AddFavourite([FromQuery] int ProductId)
        {
            var userIdClaim = User.FindFirst("UserId");
            if (userIdClaim == null)
            {
                return Unauthorized("Token does not contain UserId.");
            }
            if (!int.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized("Invalid UserId in token.");
            }

            var productExists = await _context.Products
            .AsNoTracking()
            .AnyAsync(p => p.ProductId == ProductId);

            if (!productExists)
            {
                return NotFound("Product not found");
            }

            var exists = await _context.Set<Favorite>()
            .FindAsync(userId, ProductId);

            if (exists != null)
            {
                return NoContent();
            }
            _context.Add(new Favorite
            {
                UserId = userId,
                ProductId = ProductId
            });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return NoContent();
            }
            return Created($"/api/Favourites/{ProductId}", new { isFavorite = true, productId = ProductId });
        }


        [Authorize]
        [HttpDelete("RemoveFavourite")]
        public async Task<IActionResult> RemoveFavourite([FromQuery] int ProductId)
        {
            var userIdClaim = User.FindFirst("UserId");
            if (userIdClaim == null) return Unauthorized("Token does not contain UserId.");
            if (!int.TryParse(userIdClaim.Value, out var userId)) return Unauthorized("Invalid UserId in token.");

            var fav = await _context.Set<Favorite>().FindAsync(userId, ProductId);
            if (fav == null) return NoContent();

            _context.Remove(fav);
            await _context.SaveChangesAsync();
            return NoContent();
        }

    }
}