namespace DontKnowProjectAPI.Models
{
    public class Transactions
    {
        public int TransactionsId { get; set; }
        public int PaymentId { get; set; }
        public Payment? Payments { get; set; }
        public int UserId { get; set; }
        public Users? User { get; set; }
        public int OrderId { get; set; }
        public Order? Orders { get; set; }
        
    }
}