using System.Security.Claims;
using AddisEats.Api.Authorization;
using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize(Roles = "Customer")]
[Route("api/v1/orders/{orderId:int}/complaints")]
public class ComplaintsController : ControllerBase
{
    private readonly IOrderService _orders;
    private readonly IAuthorizationService _authorization;
    private readonly IComplaintStore _complaints;
    private readonly IComplaintQueue _queue;

    public ComplaintsController(IOrderService orders, IAuthorizationService authorization,
        IComplaintStore complaints, IComplaintQueue queue)
    {
        _orders = orders;
        _authorization = authorization;
        _complaints = complaints;
        _queue = queue;
    }

    /// <summary>Record a complaint for an order and classify it in the background.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComplaintDto>> Create(int orderId, CreateComplaintRequest request)
    {
        var orderResult = _orders.GetById(orderId);
        if (!orderResult.IsSuccess)
            return NotFound(ApiProblemDetails.FromError(orderResult.Error!, Request.Path, HttpContext.TraceIdentifier));

        var allowed = await _authorization.AuthorizeAsync(User, orderResult.Value!, OrderOperations.Read);
        if (!allowed.Succeeded) return Forbid();

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId))
            return Forbid();

        var complaint = _complaints.Add(orderId, customerId, request.Text, HttpContext.TraceIdentifier);
        Response.OnCompleted(() => _queue.RaiseAsync(new ComplaintRaised(complaint.Id), CancellationToken.None).AsTask());

        return CreatedAtAction(nameof(Get), new { orderId, complaintId = complaint.Id }, ToDto(complaint));
    }

    /// <summary>Read a complaint and its classification result.</summary>
    [HttpGet("{complaintId:int}")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComplaintDto>> Get(int orderId, int complaintId)
    {
        var orderResult = _orders.GetById(orderId);
        if (!orderResult.IsSuccess)
            return NotFound(ApiProblemDetails.FromError(orderResult.Error!, Request.Path, HttpContext.TraceIdentifier));

        var allowed = await _authorization.AuthorizeAsync(User, orderResult.Value!, OrderOperations.Read);
        if (!allowed.Succeeded) return Forbid();

        var complaint = _complaints.Get(complaintId);
        if (complaint == null || complaint.OrderId != orderId) return NotFound();
        return Ok(ToDto(complaint));
    }

    private static ComplaintDto ToDto(Complaint complaint) => new(
        complaint.Id, complaint.OrderId, complaint.Text, complaint.Category,
        complaint.Confidence, complaint.CreatedOnUtc);
}
