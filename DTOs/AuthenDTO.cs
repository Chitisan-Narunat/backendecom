using DontKnowProjectAPI.Models;
namespace DontKnowProjectAPI.DTOs
{
    public class registerRQ
    {
        public string? Email { get; set; }
        public string? UserName { get; set; }
        public string? PassWord { get; set; }

    }

    public class loginRQ
    {
        public string? Email { get; set; }
        public string? PassWord { get; set; }

    }
    public class EditRoles
    {
        public Role Roles { get; set; }

    }
}
