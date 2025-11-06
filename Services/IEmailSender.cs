
namespace DontKnowProjectServices
{
    public interface IEmailSender
    {
        Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default);
        Task SendOtpAsync(string toEmail, string otp, CancellationToken ct = default)
        => SendAsync(
            toEmail,
            "Your OTP Code",
            $@"<div style=""font-family:system-ui,Segoe UI,Roboto"">
                  <h2>Verify your email</h2>
                  <p>รหัสยืนยันของคุณคือ</p>
                  <div style=""font-size:24px;font-weight:700;letter-spacing:6px"">{otp}</div>
                  <p style=""color:#666"">รหัสมีอายุ 5 นาที</p>
               </div>",
            ct
        );
    }

}

