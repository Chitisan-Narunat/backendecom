namespace DontKnowProjectAPI.Models
{
    public class Address
    {
        public int AddressId { get; set; }
        public int UserId { get; set; }
        public Users? User { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? AddressName { get; set; }
        public string? Province { get; set; }
        public string? District { get; set; }
        public string? PostalCode { get; set; }
        public string? PhoneNumber { get; set; }
        
    }
}