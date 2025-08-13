using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DontKnowProjectAPI.Models;
using DontKnowProjectAPI.Data;
using DontKnowProjectAPI.DTOs;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Reflection.Metadata.Ecma335;
using Microsoft.AspNetCore.Http.HttpResults;
using Org.BouncyCastle.Crypto.Generators;
using BCrypt.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography.X509Certificates;

namespace DontKnowProjectAPI.Controller
{
    [ApiController, Route("api/[controller]")]
    public class AuthenController : ControllerBase
    {
        private readonly AppDBContext _context;
        public AuthenController(AppDBContext context)
        {
            _context = context;
        }

        private string GenerateJwtToken(Users user)
        {
            var securityKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes("THIS_is_a_very_strong_SECRET_key@2025!!!"));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user.UserName ?? ""),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim("UserId", user.UsersId.ToString()),
                new Claim(ClaimTypes.Role, user.Roles.ToString()),
                new Claim("Roles", user.Roles.ToString())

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

        [HttpPost("Register")]
        public async Task<IActionResult> Register(registerRQ dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.PassWord) || string.IsNullOrWhiteSpace(dto.UserName))
            {
                return NotFound("Email or PassWord are none");
            }
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
            {
                return NotFound("Email already exits");
            }
            if (!dto.Email.Contains('@'))
            {
                return BadRequest("Email must contain @ in");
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
            return Ok("register Completed");
        }

        [HttpGet("Login")]
        public async Task<IActionResult> Login([FromQuery] loginRQ dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.PassWord))
            {
                return NotFound("Please Fill Email or Password");
            }
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email.ToLower());

            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.PassWord, user.PassWord))
            {
                return NotFound("Invalid Email or Password");
            }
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
    }
}