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
        public string? ProductBrand { get; set; }
        public string? ProductHeadText { get; set; }
        public decimal ProductPrice { get; set; } // ราคา
        private int _stock;
        public int Stock
        {
            get => _stock;
            set => _stock = Math.Max(0, value); // กันติดลบ
        }
        public DateTime CreatedAt { get; set; }
        public DateTime UpDatedAt { get; set; }
        public bool IsActive { get; set; }
        public ICollection<ProductImageBlob> Images { get; set; } = new List<ProductImageBlob>();

    }

    public class ProductImageBlob
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string FileName { get; set; } = string.Empty;   
        public string ContentType { get; set; } = "image/jpeg"; 
        public bool IsPrimary { get; set; } = false;            
        public int SortOrder { get; set; } = 0;                
        public byte[] Data { get; set; } = Array.Empty<byte>();
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Product? Product { get; set; }
    }

}