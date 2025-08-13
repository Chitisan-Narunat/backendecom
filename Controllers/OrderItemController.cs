using Microsoft.AspNetCore.Mvc;
using DontKnowProjectAPI.Models;
using DontKnowProjectAPI.DTOs;
using DontKnowProjectAPI.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Agreement.Srp;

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
            var userIdClaim = User.FindFirst("UserId"); // ดึง token userid
            if (userIdClaim == null) //ถ้าไม่เจอ
            {
                return Unauthorized("Token does not contain UserId.");
            }

            int userId = int.Parse(userIdClaim.Value); //แปลงtoken userid เป็นint 

            var product = await _context.Products.FindAsync(dto.ProductId); // ไปหาในdb Products ที่ตรงกับproductidที่กรอก มาแทนเก็บค่าในproduct
            if (product == null) //ถ้าไม่มี
            {
                return NotFound("Product not found"); //รีเทิร์น
            }

            var order = await _context.Orders // ค้นdb order
                .Include(o => o.OrderItem)// ที่มี orderitem
                .FirstOrDefaultAsync(o => o.UsersId == userId);//orderแรกที่ userid = useridของเรา(token)

            var address = await _context.Address //หาdb address
                .Where(a => a.UserId == userId) // ที่addressของuserid = token userid
                .FirstOrDefaultAsync(); //ที่อยู่แรก

            if (address == null) //ถ้าไม่มี
            {
                return NotFound("No Address");
            }
            if (order == null) //ถ้าไม่มี orderid ที่ตรงกับของเรา จากที่ไปดูในdb Order จะสร้างใหม่
            {
                order = new Order
                {
                    UsersId = userId, //เซฟจากtoken
                    AddressId = address.AddressId, //ดึงมาจากที่ให้ไปหาอันแรก
                    OrderDate = DateTime.UtcNow,
                    Status = PaymentStatus.Pending,
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync(); //save ให้ orderid มีไปใช้ต่อ

            }

            var orderItem = new OrderItems //ให้orderItem เป็นOrderItems แล้วแทนค่าตามที่กรอกหรือดึงมา
            {
                ProductId = dto.ProductId, //รับproductid จากdto จากfrontเองก่อน
                OrderId = order.OrderId, //ดึงมาจากที่สร้าง
                ProductPrice = product.ProductPrice, //ดึงราคามาจากproduct
                Quantity = dto.Quantity, //รับจำนวน จากdto จากfront
                TotalPrice = product.ProductPrice * dto.Quantity //ราคา*จำนวน
            };

            _context.OrderItems.Add(orderItem); //แอดลงdb orderitem

            order.ActualPrice = order.OrderItem.Sum(oi => oi.TotalPrice);

            await _context.SaveChangesAsync();

            return Ok("Add Success");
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
            {
                return Unauthorized("Token does not contain UserId.");
            }

            int userId = int.Parse(userIdClaim.Value);

            var orderItem = await _context.OrderItems
                .Include(oi => oi.Order)
                .FirstOrDefaultAsync(oi => oi.OrderItemsId == OrderItemsId && oi.Order.UsersId == userId);

            if (orderItem == null)
            {
                return NotFound("OderItemsId not existed");
            }

            orderItem.Quantity = dto.Quantity;
            orderItem.TotalPrice = orderItem.Quantity * orderItem.ProductPrice;

            _context.OrderItems.Update(orderItem);

            var order = await _context.Orders // ค้นdb order
                .Include(o => o.OrderItem)// ดึง orderitem มาด้วย
                .FirstOrDefaultAsync(o => o.UsersId == userId);//orderแรกที่ userid = useridของเรา(token)

            if (order == null)
            {
                return NotFound("No Order");
            }

            order.ActualPrice = order.OrderItem.Sum(oi => oi.TotalPrice);

            await _context.SaveChangesAsync();

            return Ok("Updated");

        }

        [HttpPut("EditStatus")]
        public async Task<IActionResult> EditStatus(int OrderId)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.OrderId == OrderId);

            if (order == null)
            {
                return NotFound();
            }

            var orderHistory = new OrderHistory()
            {
                UsersId = order.UsersId,
                AddressId = order.AddressId,
                OrderDate = order.OrderDate,
                ActualPrice = order.ActualPrice,
                Status = PaymentStatus.Paid
            };

            await _context.OrderHistories.AddAsync(orderHistory);
            await _context.SaveChangesAsync();

            try
            {
                _context.Orders.Remove(order);
                await _context.SaveChangesAsync();
            } catch (Exception ex) {
                var aaa = "";
            }
            return Ok("Status Updated");
            
        }

    }
} 
