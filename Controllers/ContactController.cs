using Microsoft.AspNetCore.Mvc;
using DontKnowProjectAPI.DTOs;
using DontKnowProjectServices;

namespace DontKnowProjectAPI.Controller
{
    [ApiController]
    [Route("api/[controller]")]
    public class ContactController : ControllerBase
    {
        private readonly IEmailSender _email;
        private readonly IConfiguration _cfg;

        public ContactController(IEmailSender email, IConfiguration cfg)
        {
            _email = email;
            _cfg = cfg;
        }

        [HttpPost("Send")]
        public async Task<IActionResult> Send([FromBody] ContactMessageDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name) ||
                string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrWhiteSpace(dto.Message))
            {
                return BadRequest("กรอกชื่อ อีเมล และข้อความให้ครบ");
            }
            if (!dto.Email.Contains("@") || dto.Email.Length > 200)
                return BadRequest("อีเมลไม่ถูกต้อง");

            var to = _cfg["Contact:To"] ?? _cfg["Smtp:FromEmail"];
            if (string.IsNullOrWhiteSpace(to))
                return StatusCode(500, "ระบบยังไม่ได้ตั้งค่าอีเมลปลายทาง");

            var subject = $"[Contact] Message from {dto.Name}";
            var html = $@"
<div style=""font-family:system-ui,Segoe UI,Roboto"">
  <h2>New customer message</h2>
  <p><b>Name:</b> {System.Net.WebUtility.HtmlEncode(dto.Name)}</p>
  <p><b>Email:</b> {System.Net.WebUtility.HtmlEncode(dto.Email)}</p>
  <p><b>Message:</b></p>
  <div style=""white-space:pre-wrap;border:1px solid #eee;padding:12px;border-radius:8px"">
    {System.Net.WebUtility.HtmlEncode(dto.Message)}
  </div>
  <p style=""color:#888;font-size:12px;margin-top:16px"">
    Sent at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC
  </p>
</div>";

            try
            {
                await _email.SendAsync(to, subject, html);
                return Ok("ส่งข้อความเรียบร้อย");
            }
            catch (Exception ex)
            {
                return StatusCode(500, "ส่งอีเมลล้มเหลว: " + ex.Message);
            }
        }
    }
}