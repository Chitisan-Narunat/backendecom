namespace DontKnowProjectAPI.Models
{
    public class OrderItems
    {
        public int OrderItemsId { get; set; } //pk แยกorderitemid
        public int OrderId { get; set; } //fk แต่orderid เดียวกันคนเดียวสั่งหลายอย่าง
        public Order? Order { get; set; }
        public int ProductId { get; set; } //fk สั่งอะไรบ้าง
        public decimal ProductPrice { get; set; }
        public Product? Product { get; set; }
        public int Quantity { get; set; } //จำนวน
        public decimal TotalPrice { get; set; } //ราคารวมแต่product id ไปคูณในcontroller

    }
}