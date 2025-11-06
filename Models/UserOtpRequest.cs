using System.ComponentModel.DataAnnotations;

namespace DontKnowProjectAPI.Models
{
    public class UserOtpRequest
    {
        [Key] public Guid Id { get; set; } = Guid.NewGuid();

        public int UserId { get; set; }
        public Users User { get; set; } = null!;

        public string Channel { get; set; } = "email";   // หรือ "sms"
        public string OtpHash { get; set; } = null!;
        public DateTime ExpireAt { get; set; }

        public int AttemptCount { get; set; } = 0;
        public int MaxAttempts { get; set; } = 5;

        public int ResendCount { get; set; } = 0;
        public int MaxResend { get; set; } = 3;

        public bool IsUsed { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // ไว้ส่งให้ client อ้างอิงตอน verify/resend
        [Required] public string RequestId { get; set; } = Guid.NewGuid().ToString("N");
    }
}
