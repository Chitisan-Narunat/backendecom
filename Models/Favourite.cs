namespace DontKnowProjectAPI.Models
{
    public class Favorite
    {   
        public int UserId { get; set; }
        public int ProductId { get; set; }
        public Users? User { get; set; }
        public Product? Product { get; set; }
        
    }
}
