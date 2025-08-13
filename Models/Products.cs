using AspNetCoreGeneratedDocument;

namespace DontKnowProjectAPI.Models
{
    public class Product
    {
        public int ProductId { get; set; } //pk id product
        public int CategoryId { get; set; } //ประเภท
        public Category? Category { get; set; }
        public string? ProductName { get; set; } // ชื่อ
        public string? ProductDescription { get; set; } //อธิบาย
        public decimal ProductPrice { get; set; } // ราคา
        public int Stock { get; set; } // เหลือ
        public DateTime CreatedAt { get; set; }
        public DateTime UpDatedAt { get; set; }
        public bool IsActive { get; set; }
        
    }
}