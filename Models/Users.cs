namespace DontKnowProjectAPI.Models
{
    public class Users
    {
        public int UsersId { get; set; } //pk
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? PassWord { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime LastUpdated { get; set; }
        public List<Order>? Orders { get; set; } //จำนวนออเดอทั้งหมด
        public List<Address>? Addresses { get; set; }
        public Role Roles { get; set; }

    }
    public enum Role
    {
        Admin,
        Member,
        God
    
    }
}

