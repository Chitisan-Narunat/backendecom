using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using DontKnowProjectAPI.Models;
using DontKnowProjectAPI.Data;
using DontKnowProjectAPI.DTOs;

namespace DontKnowProjectAPI.Controller
{
    [Authorize]
    [ApiController, Route("api/[controller]")]
    public class AddressController : ControllerBase
    {
        private readonly AppDBContext _context;
        public AddressController(AppDBContext context)
        {
            _context = context;
        }

        [HttpPost("FillAddress")]
        public async Task<IActionResult> FillAddress(AddressDTO dto)
        {
            var userIdClaim = User.FindFirst("UserId");
            if (userIdClaim == null)
            {
                return Unauthorized("Token does not contain UserId.");
            }

            int userId = int.Parse(userIdClaim.Value); //แปลงtoken userid เป็นint 

            var userExists = await _context.Users.AnyAsync(u => u.UsersId == userId);
            if (!userExists)
            {
                return BadRequest("UserId does not exist.");
            }

            if (string.IsNullOrWhiteSpace(dto.AddressName) || string.IsNullOrWhiteSpace(dto.Province)
                || string.IsNullOrWhiteSpace(dto.District) || string.IsNullOrWhiteSpace(dto.PostalCode)
                || string.IsNullOrWhiteSpace(dto.PhoneNumber))
            {
                return NotFound("Please Completed A Form");
            }

            if (string.IsNullOrWhiteSpace(dto.PostalCode) || dto.PostalCode.Length != 5 || !dto.PostalCode.All(char.IsDigit))
            {
                return BadRequest("PostalCode must be exactly 5 digits.");
            }

            if (string.IsNullOrWhiteSpace(dto.PhoneNumber) || dto.PhoneNumber.Length != 10 || !dto.PhoneNumber.All(char.IsDigit))
            {
                return BadRequest("PhoneNumber must be exactly 10 digits.");
            }

            var address = new Address
            {
                UserId = userId,
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                AddressName = dto.AddressName,
                Province = dto.Province,
                District = dto.District,
                PostalCode = dto.PostalCode,
                PhoneNumber = dto.PhoneNumber

            };
            await _context.Address.AddAsync(address);
            await _context.SaveChangesAsync();
            return Ok("Your Address Is Ready");

        }


        [HttpDelete("DelAddress")]
        public async Task<IActionResult> DelAddress(int AddressId)
        {
            var address = await _context.Address.FindAsync(AddressId);

            if (address == null)
            {
                return NotFound(new { message = "Address not found" });
            }

            _context.Address.Remove(address);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Deleted Successfully" });
        }


        [HttpPut("EditAddress")]
        public async Task<IActionResult> EditAddress(int AddressId, AddressDTO dto)
        {
            var address = await _context.Address.FindAsync(AddressId);

            if (address == null)
            {
                return NotFound(new { message = "address not found" });
            }

            address.FirstName = dto.FirstName;
            address.LastName = dto.LastName;
            address.AddressName = dto.AddressName;
            address.Province = dto.Province;
            address.District = dto.District;
            address.PostalCode = dto.PostalCode;
            address.PhoneNumber = dto.PhoneNumber;

            _context.Address.Update(address);
            await _context.SaveChangesAsync();

            return Ok("Updated");
        }


        [HttpGet("UiAddress2")]
        public async Task<IActionResult> Current(CancellationToken ct)
        {
            var userIdClaim = User.FindFirst("UserId");

            if (userIdClaim == null)
            {
                return Unauthorized("Token does not contain UserId.");
            }

            int userId = int.Parse(userIdClaim.Value);

            var items = await _context.Address
                .AsNoTracking()
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.AddressId)
                .Select(a => new
                {
                    addressId = a.AddressId,
                    userId = a.UserId,
                    firstname = a.FirstName,
                    lastname = a.LastName,
                    name = a.AddressName,
                    province = a.Province,
                    district = a.District,
                    postalCode = a.PostalCode,
                    phoneNumber = a.PhoneNumber
                })
                .ToListAsync(ct);

            return Ok(new
            {
                addressId = items.FirstOrDefault()?.addressId ?? 0,
                items
            });
        }


        [HttpGet("OrderHistory")]
        public async Task<IActionResult> OrderHistory(CancellationToken ct)
        {
            var userIdClaim = User.FindFirst("UserId");

            if (userIdClaim == null)
            {
                return Unauthorized("Token does not contain UserId.");
            }

            int userId = int.Parse(userIdClaim.Value);

            var items = await _context.OrderHistories
                .AsNoTracking()
                .Where(oh => oh.UsersId == userId)
                .OrderByDescending(oh => oh.OrderDate)
                .Select(oh => new
                {
                    orderhistoryId = oh.OrderHistoryId,
                    usersId = oh.UsersId,
                    addressId = oh.AddressId,
                    orderDate = oh.OrderDate,
                    actualPrice = oh.ActualPrice,
                    status = oh.Status
                })
                .ToListAsync(ct);

            return Ok(new
            {
                orderhistoryId = items.FirstOrDefault()?.orderhistoryId ?? 0,
                items
            });
        }


        [HttpGet("UserInfo")]
        public async Task<IActionResult> UserInfo(CancellationToken ct)
        {
            var userIdClaim = User.FindFirst("UserId");

            if (userIdClaim == null)
            {
                return Unauthorized("Token does not contain UserId.");
            }

            int userId = int.Parse(userIdClaim.Value);

            var items = await _context.Address
                .Include(a => a.User)
                .AsNoTracking()
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.AddressId)
                .Select(a => new
                {
                    Userid = a.UserId,
                    firstName = a.FirstName,
                    lastName = a.LastName,
                    phoneNumber = a.PhoneNumber,
                    email = a.User.Email,
                    userName = a.User.UserName
                })
                .ToListAsync(ct);
            return Ok(new
            {
                userId = items.FirstOrDefault()?.Userid ?? 0,
                items
            });
        }

    }
}
