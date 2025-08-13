using System.ComponentModel.DataAnnotations;

namespace DontKnowProjectAPI.DTOs
{
    public class AddressDTO
    {
        public int AddressId { get; }
        public int UserId { get; }
        public string? AddressName { get; set; }
        public string? Province { get; set; }
        public string? District { get; set; }
        public string? PostalCode { get; set; }
        public string? PhoneNumber { get; set; }

    }
}