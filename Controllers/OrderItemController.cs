using Microsoft.AspNetCore.Mvc;
using DontKnowProjectAPI.Models;
using DontKnowProjectAPI.DTOs;
using DontKnowProjectAPI.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace DontKnowProjectAPI.Controller
{
    [Authorize]
    [ApiController, Route("api/[controller]")]
    public class OrderItemController : ControllerBase
    {
        private readonly AppDBContext _context;
        public OrderItemController(AppDBContext context)
        {
            _context = context;
        }

        [HttpPost("AddItem")]
        public async Task<IActionResult> AddProduct(OrderItemDTO dto)
        {
            var userIdClaim = User.FindFirst("UserId");
            if (userIdClaim == null) return Unauthorized("Token does not contain UserId.");
            int userId = int.Parse(userIdClaim.Value);

            var product = await _context.Products.FindAsync(dto.ProductId);
            if (product == null) return NotFound("Product not found");

            // หา/สร้าง order pending ของผู้ใช้
            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.UsersId == userId && o.Status == PaymentStatus.Pending);

            var address = await _context.Address
                .Where(a => a.UserId == userId)
                .FirstOrDefaultAsync();
            if (address == null) return NotFound("No Address");

            if (order == null)
            {
                order = new Order
                {
                    UsersId = userId,
                    AddressId = address.AddressId,
                    OrderDate = DateTime.UtcNow,
                    Status = PaymentStatus.Pending,
                    ActualPrice = 0m
                };
                _context.Orders.Add(order);
                await _context.SaveChangesAsync(); // ให้มี OrderId ก่อน
            }

            // 🔹 UPSERT: ถ้ามีสินค้าเดิมแล้ว → บวกจำนวน แทนการสร้างแถวใหม่
            var existing = await _context.OrderItems
                .FirstOrDefaultAsync(i => i.OrderId == order.OrderId && i.ProductId == dto.ProductId);

            if (existing != null)
            {
                existing.Quantity += dto.Quantity;
                existing.TotalPrice = existing.Quantity * existing.ProductPrice;
                _context.OrderItems.Update(existing);
            }
            else
            {
                var orderItem = new OrderItems
                {
                    ProductId = dto.ProductId,
                    OrderId = order.OrderId,
                    ProductPrice = product.ProductPrice,
                    Quantity = dto.Quantity,
                    TotalPrice = product.ProductPrice * dto.Quantity
                };
                _context.OrderItems.Add(orderItem);
            }

            await _context.SaveChangesAsync();

            order.ActualPrice = await _context.OrderItems
                .Where(oi => oi.OrderId == order.OrderId)
                .SumAsync(oi => oi.TotalPrice);

            _context.Orders.Update(order);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Add Success",
                orderId = order.OrderId,
                actualPrice = order.ActualPrice
            });
        }


        [HttpDelete("DropItem")]
        public async Task<IActionResult> DropProduct(int OrderItemsId)
        {
            var userIdClaim = User.FindFirst("UserId"); // token userid
            if (userIdClaim == null)
            {
                return Unauthorized("Token does not contain UserId.");
            }

            int userId = int.Parse(userIdClaim.Value);

            var orderItem = await _context.OrderItems
                .Include(oi => oi.Order)
                .FirstOrDefaultAsync(oi => oi.OrderItemsId == OrderItemsId);

            if (orderItem == null || orderItem.Order == null || orderItem.Order.UsersId != userId)
            {
                return NotFound();
            }

            var order = await _context.Orders // ค้นdb order
                .Include(o => o.OrderItem)// ที่มี orderitem
                .FirstOrDefaultAsync(o => o.UsersId == userId);//orderแรกที่ userid = useridของเรา(token)

            if (order == null)
            {
                return NotFound("No Order");
            }

            order.OrderItem.Remove(orderItem);
            order.ActualPrice = order.OrderItem.Sum(oi => oi.TotalPrice);

            _context.Orders.Update(order);
            await _context.SaveChangesAsync();

            return Ok("Order deleted");
        }


        [HttpPut("EditQuantity")]
        public async Task<IActionResult> EditQuantity(EditQuantityDTO dto, int OrderItemsId)
        {
            var userIdClaim = User.FindFirst("UserId");
            if (userIdClaim == null)
                return Unauthorized("Token does not contain UserId.");

            int userId = int.Parse(userIdClaim.Value);

            var orderItem = await _context.OrderItems
                .Include(oi => oi.Order)
                .Include(oi => oi.Product)
                .FirstOrDefaultAsync(oi => oi.OrderItemsId == OrderItemsId && oi.Order.UsersId == userId);

            if (orderItem == null)
                return NotFound("OderItemsId not existed");

            if (dto.Quantity <= 0) dto.Quantity = 1;

            // เช็คกับสต็อกจริง
            var product = orderItem.Product!;
            if (dto.Quantity > product.Stock)
                return Conflict($"สต็อกคงเหลือ {product.Stock} ชิ้น ไม่สามารถตั้ง {dto.Quantity} ชิ้นได้");

            orderItem.Quantity = dto.Quantity;
            orderItem.TotalPrice = orderItem.Quantity * orderItem.ProductPrice;
            _context.OrderItems.Update(orderItem);

            var order = await _context.Orders
                .Include(o => o.OrderItem)
                .FirstOrDefaultAsync(o => o.UsersId == userId && o.Status == PaymentStatus.Pending);

            if (order == null)
                return NotFound("No Order");

            order.ActualPrice = order.OrderItem.Sum(oi => oi.TotalPrice);

            await _context.SaveChangesAsync();
            return Ok("Updated");
        }

        [HttpPut("EditStatus")]
        public async Task<IActionResult> EditStatus(
            [FromQuery] int OrderId,
            [FromQuery] int? AddressId = null,
            [FromQuery] decimal? ShippingFee = null  //รับค่าส่งจาก frontend
        )
        {
            using var tx = await _context.Database.BeginTransactionAsync();

            var order = await _context.Orders
                .Include(o => o.OrderItem)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(x => x.OrderId == OrderId);

            if (order == null)
            {
                return NotFound("Order not found");
            }

            if (order.Status != PaymentStatus.Pending)
            {
                return Conflict("สถานะออเดอร์นี้ไม่สามารถชำระเงินซ้ำได้");
            }
            if (AddressId.HasValue)
            {
                order.AddressId = AddressId.Value;

            }
            if (!(order.AddressId > 0))
            {
                return BadRequest("กรุณาเลือกที่อยู่ก่อนชำระเงิน");
            }
            foreach (var item in order.OrderItem)
            {
                var product = item.Product!;
                if (product.Stock < item.Quantity)
                {
                    return Conflict($"สินค้า \"{product.ProductName}\" เหลือ {product.Stock} ชิ้น น้อยกว่าที่สั่ง {item.Quantity} ชิ้น");
                }
            }
            foreach (var item in order.OrderItem)
            {
                var product = item.Product!;
                product.Stock = Math.Max(0, product.Stock - item.Quantity);
                product.UpDatedAt = DateTime.UtcNow;
                if (product.Stock == 0) product.IsActive = false;
                _context.Products.Update(product);
            }

            decimal itemsTotal = order.ActualPrice;
            decimal shipping = ShippingFee ?? 0m;
            decimal grandTotal = itemsTotal + shipping;

            var orderHistory = new OrderHistory
            {
                UsersId = order.UsersId,
                AddressId = order.AddressId,
                OrderDate = order.OrderDate,
                ActualPrice = grandTotal,
                Status = PaymentStatus.Paid

            };

            await _context.OrderHistories.AddAsync(orderHistory);

            _context.Orders.Remove(order);

            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new
            {
                message = "ชำระเงินสำเร็จ: ตัดสต็อกและย้ายออเดอร์ไป OrderHistory แล้ว",
                grandTotal,
                shipping
            });
        }


        [HttpGet("Current")]
        public async Task<IActionResult> Current(CancellationToken ct)
        {
            var userIdClaim = User.FindFirst("UserId");
            if (userIdClaim == null)
            {
                return Unauthorized("Token does not contain UserId.");
            }

            int userId = int.Parse(userIdClaim.Value);

            var order = await _context.Orders //หาorder ที่มีสถานะเป็นpending 
                .Include(o => o.OrderItem) //รวมorder orderitem
                .ThenInclude(oi => oi.Product) // และรวม orderitem orderitem.product เพื่อดู
                .AsNoTracking()
                .Where(o => o.UsersId == userId && o.Status == PaymentStatus.Pending) // orderของuserid == userid ของtoken และstatus เป็นpending 
                .OrderByDescending(o => o.OrderDate) //เรียงจากorderdate ล่าสุด
                .FirstOrDefaultAsync(ct);

            if (order == null)
            {
                return Ok(new { orderId = 0, items = Array.Empty<object>(), actualPrice = 0m });
            }

            var items = order.OrderItem.Select(oi => new
            {
                orderItemsId = oi.OrderItemsId,
                productId = oi.ProductId,
                name = oi.Product?.ProductName,
                productDescription = oi.Product?.ProductDescription,
                price = oi.ProductPrice,
                qty = oi.Quantity,
                subtotal = oi.TotalPrice,
            });

            return Ok(new
            {
                orderId = order.OrderId,
                items,
                actualPrice = order.ActualPrice,

            });
        }
    }
}
