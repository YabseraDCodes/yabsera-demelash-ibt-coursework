using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/payments/provider")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentProvider _paymentProvider;

    public PaymentsController(IPaymentProvider paymentProvider)
    {
        _paymentProvider = paymentProvider;
    }

    [HttpGet]
    public IActionResult GetProvider()
    {
        return Ok(new { provider = _paymentProvider.Name });
    }
}
