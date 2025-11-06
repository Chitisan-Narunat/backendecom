using System.ComponentModel.DataAnnotations;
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

    public class RegisterInitDto
    {
        [Required, EmailAddress] public string Email { get; set; } = null!;
        [Required] public string UserName { get; set; } = null!;
        [Required, MinLength(6)] public string PassWord { get; set; } = null!;
    }

    public class RegisterVerifyDto
    {
        [Required] public string RequestId { get; set; } = null!;
        [Required, StringLength(6, MinimumLength = 4)] public string Otp { get; set; } = null!;
    }

    public class RegisterResendDto
    {
        [Required] public string RequestId { get; set; } = null!;
    }

    public class ForgotInitDto
    {
        public string Email { get; set; } = default!;
    }

    public class ForgotResetDto
    {
        public string RequestId { get; set; } = default!;
        public string Otp { get; set; } = default!;
        public string NewPassword { get; set; } = default!;
    }  
}
