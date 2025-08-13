using Microsoft.AspNetCore.Mvc;
using DontKnowProjectAPI.Models;
using DontKnowProjectAPI.Data;
using DontKnowProjectAPI.DTOs;

namespace DontKnowProjectAPI.Controller
{
    [ApiController, Route("api/[controller]")]
    public class PaymentController : ControllerBase
    {
        private readonly AppDBContext _context;
        public PaymentController(AppDBContext context)
        {
            _context = context;
        }

      

    }
}