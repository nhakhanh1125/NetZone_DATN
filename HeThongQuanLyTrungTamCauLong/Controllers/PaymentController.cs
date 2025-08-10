using Microsoft.AspNetCore.Mvc;
using NETZONE_BackEnd.Services;
using NETZONE_Shared.DTOs.PayOS;

namespace NETZONE_BackEnd.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentController : ControllerBase
    {
        private readonly PayosService _payosService;

        public PaymentController(PayosService payosService)
        {
            _payosService = payosService;
        }

        [HttpPost("register-course")]
        public async Task<IActionResult> RegisterCoursePayment([FromBody] CreatePaymentRequestDto request)
        {
            var paymentUrl = await _payosService.CreateCoursePaymentLinkAsync(request);
            return Ok(new { paymentUrl });
        }
    }
}
