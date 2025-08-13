namespace DontKnowProjectAPI.DTOs
{
    public class OrderItemDTO
    {
        public int OrderId { get; }
        public int ProductId { get; set; }
        public decimal ProductPrice { get; }
        public int Quantity { get; set; }
        public decimal TotalPrice { get; }

    }
    public class EditQuantityDTO
    {
        public int Quantity { get; set; }
        
    }
}