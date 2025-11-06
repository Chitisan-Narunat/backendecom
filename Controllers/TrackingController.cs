using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DontKnowProjectAPI.Data;
using Microsoft.AspNetCore.Authorization;


namespace DontKnowProjectAPI.Controller
{
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TrackingController : ControllerBase
{
    private readonly AppDBContext _context;

    public TrackingController(AppDBContext context)
    {
        _context = context;
    }

    [HttpGet("MyOrders")]
    public async Task<IActionResult> MyOrders()
    {
        var userIdClaim = User.FindFirst("UserId")?.Value;
        if (userIdClaim == null) return Unauthorized("Missing userId");

        int userId = int.Parse(userIdClaim);

        var orders = await _context.OrderHistories
            .Where(o => o.UsersId == userId)
            .OrderByDescending(o => o.OrderDate)
            .Select(o => new
            {
                o.OrderHistoryId,
                o.OrderDate,
                o.ActualPrice,
                o.Status,
                TrackingStatus = GetMockStatus(o.OrderDate),
                TrackingTimeline = GetMockTimeline(o.OrderDate)
            })
            .ToListAsync();

        return Ok(orders);
    }

    private static string GetMockStatus(DateTime date)
    {
        var elapsed = DateTime.UtcNow - date;
        if (elapsed.TotalHours < 12) return "กำลังจัดเตรียมสินค้า";
        if (elapsed.TotalHours < 36) return "อยู่ระหว่างขนส่ง";
        if (elapsed.TotalHours < 72) return "กำลังนำจ่าย";
        return "จัดส่งสำเร็จแล้ว";
    }

    private static IEnumerable<object> GetMockTimeline(DateTime date)
    {
        var steps = new[]
        {
            new { Label = "คำสั่งซื้อสำเร็จ", At = date },
            new { Label = "เตรียมสินค้า", At = date.AddHours(6) },
            new { Label = "ออกจากคลังสินค้า", At = date.AddHours(24) },
            new { Label = "อยู่ระหว่างขนส่ง", At = date.AddHours(36) },
            new { Label = "ถึงศูนย์ปลายทาง", At = date.AddHours(60) },
            new { Label = "จัดส่งสำเร็จ", At = date.AddHours(72) },
        };

        return steps;
    }
}
}