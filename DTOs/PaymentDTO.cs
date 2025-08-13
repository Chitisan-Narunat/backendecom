namespace DontKnowProjectAPI.DTOs
{
    public class PaymentDTO
    {
        public int OrderId { get; }
        public int UserId { get; }
        public decimal TotalBill { get; }
        public string? PaymentMethod{ get; set; }
        public enum PaymentStatus { get }
        public DateTime PaidAt { get; }
        
    }
}