using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DontKnowProjectAPI.Models;
using DontKnowProjectAPI.Data;
using DontKnowProjectAPI.DTOs;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using DontKnowProjectServices;

namespace DontKnowProjectAPI.Controller
{
    [ApiController, Route("api/[controller]")]
    public class AuthenController : ControllerBase
    {
        private readonly AppDBContext _context;
        private readonly IEmailSender _email;
        private readonly IWebHostEnvironment _env;


        public AuthenController(AppDBContext context, IEmailSender email, IWebHostEnvironment env)
        {
            _context = context;
            _email = email;
            _env = env;

        }

        private string GenerateJwtToken(Users user)
        {
            var securityKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes("THIS_is_a_very_strong_SECRET_key@2025!!!"));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user.UserName ?? ""),
                new Claim("UserName", user.UserName ?? ""),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim("Email", user.Email ?? ""),
                new Claim("UserId", user.UsersId.ToString()),
                new Claim(ClaimTypes.Role, user.Roles.ToString()),
                new Claim("Roles", user.Roles.ToString()),

            };

            var token = new JwtSecurityToken(
                issuer: "guy",
                audience: "guy",
                claims: claims,
                expires: DateTime.Now.AddHours(3),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static string GenerateNumericOtp(int digits = 6)
        {
            using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
            var bytes = new byte[4];
            rng.GetBytes(bytes);
            var num = BitConverter.ToUInt32(bytes, 0) % (uint)Math.Pow(10, digits);
            return num.ToString(new string('0', digits)); // zero-pad
        }

        private static string HashOtp(string otp)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            var salt = "otp_salt_v1";
            var raw = System.Text.Encoding.UTF8.GetBytes(otp + salt);
            var hash = sha.ComputeHash(raw);
            return Convert.ToBase64String(hash);
        }

        private static bool VerifyOtp(string otp, string storedHash) => HashOtp(otp) == storedHash;


        [HttpPost("Register")]
        public async Task<IActionResult> Register(registerRQ dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrWhiteSpace(dto.PassWord) ||
                string.IsNullOrWhiteSpace(dto.UserName))
            {
                return BadRequest("กรุณากรอกข้อมูลให้ครบ");
            }

            // ตรวจซ้ำในระบบ
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
            {
                return BadRequest("อีเมลนี้มีอยู่แล้ว");
            }

            // ตรวจรูปแบบอีเมลขั้นพื้นฐาน
            if (!dto.Email.Contains("@") ||
                (!dto.Email.EndsWith(".com", StringComparison.OrdinalIgnoreCase) &&
                 !dto.Email.EndsWith(".net", StringComparison.OrdinalIgnoreCase)))
            {
                return BadRequest("อีเมลต้องมีเครื่องหมาย @ และลงท้ายด้วย .com หรือ .net");
            }

            var user = new Users
            {
                UserName = dto.UserName,
                Email = dto.Email.ToLower(),
                PassWord = BCrypt.Net.BCrypt.HashPassword(dto.PassWord),
                Roles = Role.Member
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return Ok("Register completed");
        }

        [HttpGet("Login")]
        public async Task<IActionResult> Login([FromQuery] loginRQ dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.PassWord))
                return BadRequest("Please Fill Email or Password");

            var email = dto.Email.ToLower();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.PassWord, user.PassWord))
                return Unauthorized("Invalid Email or Password");

            if (!user.IsVerified)
                return Unauthorized(new { message = "Please verify your account via OTP.", code = "UNVERIFIED" });

            var token = GenerateJwtToken(user);
            return Ok(new { token });
        }


        [HttpPut("EditRole")]
        public async Task<IActionResult> EditRole(int UsersId, EditRoles dto)
        {
            var role = await _context.Users.FindAsync(UsersId);
            if (role == null)
            {
                return NotFound("User not existed");
            }

            role.Roles = dto.Roles;

            _context.Users.Update(role);
            await _context.SaveChangesAsync();

            return Ok("Updated");
        }

        [HttpPost("Register/Init")]
        public async Task<IActionResult> RegisterInit([FromBody] RegisterInitDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // --- Normalize & basic validation ---
            var email = dto.Email?.Trim().ToLowerInvariant();
            var userName = dto.UserName?.Trim();
            var pass = dto.PassWord?.Trim();

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(userName) ||
                string.IsNullOrWhiteSpace(pass))
            {
                return BadRequest("กรุณากรอกชื่อผู้ใช้ อีเมล และรหัสผ่านให้ครบ");
            }

            // ต้องมี @ และลงท้ายด้วย .com หรือ .net
            if (!email.Contains("@") ||
                (!email.EndsWith(".com", StringComparison.OrdinalIgnoreCase) &&
                 !email.EndsWith(".net", StringComparison.OrdinalIgnoreCase)))
            {
                return BadRequest("อีเมลต้องมีเครื่องหมาย @ และลงท้ายด้วย .com หรือ .net");
            }

            // --- ค้นหาผู้ใช้เดิมด้วยอีเมลที่ normalize แล้ว ---
            var existed = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            Users user;

            if (existed == null)
            {
                user = new Users
                {
                    UserName = userName,
                    Email = email,
                    PassWord = BCrypt.Net.BCrypt.HashPassword(pass),
                    Roles = Role.Member,
                    IsVerified = false
                };
                _context.Users.Add(user);
                await _context.SaveChangesAsync();
            }
            else
            {
                if (existed.IsVerified) return Conflict("Email already registered.");
                user = existed;
            }

            // --- สร้าง & เก็บ OTP ---
            var otp = GenerateNumericOtp(6);
            var req = new UserOtpRequest
            {
                RequestId = Guid.NewGuid().ToString(),
                UserId = user.UsersId,
                Channel = "email",
                OtpHash = HashOtp(otp),
                ExpireAt = DateTime.UtcNow.AddMinutes(5),
                MaxAttempts = 5,
                MaxResend = 3
            };

            _context.UserOtpRequests.Add(req);
            await _context.SaveChangesAsync();

            if (_env.IsDevelopment()) Console.WriteLine($"[DEV OTP] {user.Email} => {otp}");

            try
            {
                await _email.SendOtpAsync(user.Email!, otp);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Failed to send OTP email: {ex.Message}");
            }

            return Ok(new { requestId = req.RequestId });
        }


        [HttpPost("Register/Verify")]
        public async Task<IActionResult> RegisterVerify([FromBody] RegisterVerifyDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var req = await _context.UserOtpRequests
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.RequestId == dto.RequestId);

            if (req == null) return NotFound("Invalid request.");
            if (req.IsUsed) return BadRequest("Request already completed.");
            if (DateTime.UtcNow > req.ExpireAt) return BadRequest("OTP expired.");
            if (req.AttemptCount >= req.MaxAttempts) return BadRequest("Too many attempts.");

            req.AttemptCount += 1;

            if (!VerifyOtp(dto.Otp, req.OtpHash))
            {
                await _context.SaveChangesAsync();
                return BadRequest("Invalid OTP.");
            }

            req.IsUsed = true;
            req.User.IsVerified = true;
            req.User.EmailVerifiedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            var token = GenerateJwtToken(req.User);
            return Ok(new { verified = true, token });
        }

        [HttpPost("Register/Resend")]
        public async Task<IActionResult> RegisterResend([FromBody] RegisterResendDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var req = await _context.UserOtpRequests
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.RequestId == dto.RequestId);

            if (req == null) return NotFound("Invalid request.");
            if (req.IsUsed) return BadRequest("Request already completed.");
            if (req.ResendCount >= req.MaxResend) return BadRequest("Resend limit reached.");
            if (req.User.IsVerified) return BadRequest("User already verified.");

            var otp = GenerateNumericOtp(6);
            req.OtpHash = HashOtp(otp);
            req.ExpireAt = DateTime.UtcNow.AddMinutes(5);
            req.ResendCount += 1;

            await _context.SaveChangesAsync();

            await _email.SendOtpAsync(req.User.Email!, otp);

            return Ok(new { requestId = req.RequestId });
        }

        [HttpPost("Forgot/Init")]
        public async Task<IActionResult> ForgotInit([FromBody] ForgotInitDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var email = dto.Email?.Trim().ToLower();
            if (string.IsNullOrEmpty(email)) return BadRequest("Email is required.");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null) return NotFound("Email not found.");

            var opens = await _context.UserOtpRequests
                .Where(r => r.UserId == user.UsersId && !r.IsUsed && r.Channel == "reset" && r.ExpireAt > DateTime.UtcNow)
                .ToListAsync();
            foreach (var r in opens) r.IsUsed = true;

            var otp = GenerateNumericOtp(6);
            var req = new UserOtpRequest
            {
                RequestId = Guid.NewGuid().ToString(),
                UserId = user.UsersId,
                Channel = "reset",
                OtpHash = HashOtp(otp),
                ExpireAt = DateTime.UtcNow.AddMinutes(5),
                MaxAttempts = 5,
                MaxResend = 3
            };

            _context.UserOtpRequests.Add(req);
            await _context.SaveChangesAsync();

            await _email.SendAsync(
                toEmail: user.Email!,
                subject: "Password reset code",
                htmlBody: $@"<div style=""font-family:system-ui,Segoe UI,Roboto"">
                                <h2>ตั้งรหัสผ่านใหม่</h2>
                                <p>รหัสยืนยันของคุณคือ</p>
                                <div style=""font-size:24px;font-weight:700;letter-spacing:6px"">{otp}</div>
                                <p style=""color:#666"">รหัสมีอายุ 5 นาที</p>
                            </div>"
            );

            return Ok(new { requestId = req.RequestId });
        }

        [HttpPost("Forgot/Reset")]
        public async Task<IActionResult> ForgotReset([FromBody] ForgotResetDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (string.IsNullOrWhiteSpace(dto.NewPassword)) return BadRequest("New password required.");

            var req = await _context.UserOtpRequests
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.RequestId == dto.RequestId && r.Channel == "reset");

            if (req == null) return NotFound("Invalid request.");
            if (req.IsUsed) return BadRequest("Request already completed.");
            if (DateTime.UtcNow > req.ExpireAt) return BadRequest("OTP expired.");
            if (req.AttemptCount >= req.MaxAttempts) return BadRequest("Too many attempts.");

            req.AttemptCount += 1;

            if (!VerifyOtp(dto.Otp, req.OtpHash))
            {
                await _context.SaveChangesAsync();
                return BadRequest("Invalid OTP.");
            }

            req.User.PassWord = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            req.IsUsed = true;
            req.User.LastUpdated = DateTime.UtcNow; // ถ้าคุณมีฟิลด์นี้

            await _context.SaveChangesAsync();
            return Ok(new { reset = true });
        }

    }
}