namespace DontKnowProjectAPI.Models
{
    public class OrderHistory
    {
        public int OrderHistoryId { get; set; }
        public int UsersId { get; set; } //fk คนสั่ง
        public Users? User { get; set; }
        public int AddressId { get; set; }
        public Address? Address { get; set; }
        public List<OrderItems> OrderItem { get; set; } = new(); //ลิสออเดอร์ทั้งหมด
        public DateTime OrderDate { get; set; } //สั่งวันไหน
        public decimal ActualPrice { get; set; } // ราคารวมทั้งออเดอร์ คูณใน controller
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    }

}