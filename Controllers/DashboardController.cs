using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DontKnowProjectAPI.Data;
using DontKnowProjectAPI.Models;

namespace DontKnowProjectAPI.Controller
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController : ControllerBase
    {
        private readonly AppDBContext _context;
        public DashboardController(AppDBContext context)
        {
            _context = context;
        }

        [HttpGet("Summary")]
        public async Task<IActionResult> GetSummary()
        {
            var totalRevenue = await _context.OrderHistories
                .AsNoTracking()
                .Where(o => o.Status == PaymentStatus.Paid)
                .SumAsync(o => o.ActualPrice);

            var totalOrders = await _context.OrderHistories.AsNoTracking().CountAsync();
            var totalUsers = await _context.Users.AsNoTracking().CountAsync();
            var totalProducts = await _context.Products.AsNoTracking().CountAsync();

            var grouped = await _context.OrderHistories
                .AsNoTracking()
                .GroupBy(o => o.Status)
                .Select(g => new { status = g.Key.ToString(), count = g.Count() })
                .ToListAsync();

            return Ok(new
            {
                totalRevenue,
                totalOrders,
                totalUsers,
                totalProducts,
                orderStatusSummary = grouped
            });
        }


        [HttpGet("MonthlyRevenue")]
        public async Task<IActionResult> GetMonthlyRevenue()
        {
            var now = DateTime.UtcNow;
            var start = new DateTime(now.Year, now.Month, 1).AddMonths(-11);
            var end = new DateTime(now.Year, now.Month, 1).AddMonths(1);

            var raw = await _context.OrderHistories
                .AsNoTracking()
                .Where(o => o.Status == PaymentStatus.Paid &&
                            o.OrderDate >= start && o.OrderDate < end)
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    revenue = g.Sum(x => x.ActualPrice)
                })
                .ToListAsync();

            var result = new List<object>();
            for (int i = 0; i < 12; i++)
            {
                var d = start.AddMonths(i);
                var found = raw.FirstOrDefault(x => x.Year == d.Year && x.Month == d.Month);
                var revenue = found?.revenue ?? 0m;
                var label = d.ToString("MMM yyyy", CultureInfo.InvariantCulture);

                result.Add(new
                {
                    year = d.Year,
                    month = d.Month,
                    label,
                    revenue
                });
            }

            return Ok(result);
        }


        [HttpGet("ThisMonthRevenue")]
        public async Task<IActionResult> GetThisMonthRevenue()
        {
            var now = DateTime.UtcNow;
            var start = new DateTime(now.Year, now.Month, 1);
            var end = start.AddMonths(1);

            var revenue = await _context.OrderHistories
                .AsNoTracking()
                .Where(o => o.Status == PaymentStatus.Paid &&
                            o.OrderDate >= start && o.OrderDate < end)
                .SumAsync(o => o.ActualPrice);

            return Ok(new
            {
                year = now.Year,
                month = now.Month,
                label = start.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
                revenue
            });
        }


        [HttpGet("TopProducts")]
        public async Task<IActionResult> GetTopProducts([FromQuery] int top = 5)
        {
            // นับเฉพาะออเดอร์ที่ชำระแล้ว
            var q = await _context.OrderHistories
                .Where(h => h.Status == PaymentStatus.Paid)
                .SelectMany(h => h.OrderItem)
                .GroupBy(oi => new { oi.ProductId, oi.Product.ProductName })
                .Select(g => new
                {
                    productId = g.Key.ProductId,
                    productName = g.Key.ProductName,
                    totalQty = g.Sum(x => x.Quantity),
                    revenue = g.Sum(x => x.TotalPrice)
                })
                .OrderByDescending(x => x.revenue)
                .ThenByDescending(x => x.totalQty)
                .Take(top)
                .ToListAsync();

            return Ok(q);
        }


        [HttpGet("TopCustomers")]
        public async Task<IActionResult> GetTopCustomers([FromQuery] int top = 5)
        {
            var data = await _context.OrderHistories
                .AsNoTracking()
                .Where(oh => oh.Status == PaymentStatus.Paid)
                .GroupBy(oh => oh.UsersId)
                .Select(g => new
                {
                    userId = g.Key,
                    totalOrders = g.Count(),
                    revenue = g.Sum(x => x.ActualPrice)
                })
                .OrderByDescending(x => x.revenue)
                .ThenByDescending(x => x.totalOrders)
                .Take(top)
                .Join(_context.Users.AsNoTracking(),
                      s => s.userId,
                      u => u.UsersId,
                      (s, u) => new
                      {
                          s.userId,
                          userName = u.UserName ?? "(No name)",
                          email = u.Email ?? "",
                          s.totalOrders,
                          s.revenue
                      })
                .ToListAsync();

            return Ok(data);
        }


        [HttpGet("CategoryRevenue")]
        public async Task<IActionResult> GetCategoryRevenue()
        {
            // include Product -> Category เพื่อเอาชื่อหมวด
            var data = await _context.OrderHistories
                .AsNoTracking()
                .Where(oh => oh.Status == PaymentStatus.Paid)
                .Include(oh => oh.OrderItem)
                .ThenInclude(oi => oi.Product!)
                .ThenInclude(p => p.Category)
                .SelectMany(oh => oh.OrderItem)
                .GroupBy(oi => new
                {
                    CategoryId = oi.Product!.CategoryId,
                    CategoryName = oi.Product!.Category != null
                        ? oi.Product!.Category.CategoryName
                        : null
                })
                .Select(g => new
                {
                    categoryId = g.Key.CategoryId,
                    categoryName = g.Key.CategoryName ?? "(Uncategorized)",
                    revenue = g.Sum(x => x.TotalPrice),
                    totalQty = g.Sum(x => x.Quantity)
                })
                .OrderByDescending(x => x.revenue)
                .ToListAsync();

            return Ok(data);
        }


        [HttpGet("RecentOrders")]
        public async Task<IActionResult> GetRecentOrders([FromQuery] int take = 10)
        {
            var data = await _context.OrderHistories
                .AsNoTracking()
                .OrderByDescending(o => o.OrderDate)
                .Take(take)
                .Join(_context.Users.AsNoTracking(),
                      oh => oh.UsersId,
                      u => u.UsersId,
                      (oh, u) => new
                      {
                          orderHistoryId = oh.OrderHistoryId,
                          userName = u.UserName ?? "(No name)",
                          email = u.Email ?? "",
                          orderDate = oh.OrderDate,
                          status = oh.Status.ToString(),
                          actualPrice = oh.ActualPrice
                      })
                .ToListAsync();

            return Ok(data);
        }
    }
}