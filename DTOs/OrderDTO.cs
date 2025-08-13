using DontKnowProjectAPI.Models;

namespace DontKnowProjectAPI.DTOs
{
    public class OrderDTO
    {
        public int OrderId { get; }
        public int UserId { get; }
        public List<OrderItems> OrderItem { get; set; } = new();
        public DateTime OrderDate { get; } //สั่งวันไหน
        public decimal ActualPrice { get; } // ราคารวมทั้งออเดอร์ คูณใน controll
        public PaymentStatus Status { get; set; }
        
    }
}