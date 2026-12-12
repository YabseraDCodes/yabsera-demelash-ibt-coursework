using AddisEats.Api.Authorization;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/orders/{id:int}/confirmation-photo")]
public class OrderConfirmationPhotosController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IAuthorizationService _authorizationService;
    private readonly PhotoService _photoService;
    private readonly IFileStorage _fileStorage;

    public OrderConfirmationPhotosController(
        IOrderService orderService,
        IAuthorizationService authorizationService,
        PhotoService photoService,
        IFileStorage fileStorage)
    {
        _orderService = orderService;
        _authorizationService = authorizationService;
        _photoService = photoService;
        _fileStorage = fileStorage;
    }

    /// <summary>Upload or replace the delivery confirmation photo for an assigned order.</summary>
    [HttpPost]
    [Authorize(Roles = "Courier")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [ProducesResponseType(typeof(OrderConfirmationPhotoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Upload(int id, [FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        var orderResult = _orderService.GetById(id);
        if (!orderResult.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(orderResult.Error!, Request.Path,
                HttpContext.TraceIdentifier));
        }

        var order = orderResult.Value!;
        var courierCheck = await _authorizationService.AuthorizeAsync(
            User, order, OrderOperations.UploadConfirmation);
        if (!courierCheck.Succeeded)
        {
            return Forbid();
        }

        var photoResult = await _photoService.SaveAsync(file, cancellationToken);
        if (!photoResult.IsSuccess)
        {
            return StatusCode(photoResult.Error!.Status,
                ApiProblemDetails.FromError(photoResult.Error, Request.Path, HttpContext.TraceIdentifier));
        }

        var oldName = order.ConfirmationPhotoStoredName;
        var photo = photoResult.Value!;
        order.ConfirmationPhotoStoredName = photo.StoredName;
        order.ConfirmationPhotoOriginalName = photo.OriginalName;
        order.ConfirmationPhotoContentType = photo.ContentType;

        if (oldName != null)
        {
            await _fileStorage.DeleteAsync(oldName, cancellationToken);
        }

        var response = new OrderConfirmationPhotoResponse
        {
            OrderId = order.Id,
            PhotoUrl = $"/api/v1/orders/{order.Id}/confirmation-photo",
            FileName = photo.OriginalName
        };
        return CreatedAtAction(nameof(GetPhoto), new { id }, response);
    }

    /// <summary>Read the confirmation photo for an order the caller is allowed to read.</summary>
    [HttpGet]
    [Produces("image/jpeg", "image/png", "image/webp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPhoto(int id, CancellationToken cancellationToken)
    {
        var orderResult = _orderService.GetById(id);
        if (!orderResult.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(orderResult.Error!, Request.Path,
                HttpContext.TraceIdentifier));
        }

        var order = orderResult.Value!;
        var accessCheck = await _authorizationService.AuthorizeAsync(User, order, OrderOperations.Read);
        if (!accessCheck.Succeeded)
        {
            return Forbid();
        }

        if (order.ConfirmationPhotoStoredName == null)
        {
            return NotFound(ApiProblemDetails.Create("PHOTO_NOT_FOUND", 404,
                "Photo not found", "The confirmation photo was not found.", Request.Path,
                traceId: HttpContext.TraceIdentifier));
        }

        var stream = await _fileStorage.OpenAsync(order.ConfirmationPhotoStoredName, cancellationToken);
        if (stream == null)
        {
            return NotFound(ApiProblemDetails.Create("PHOTO_NOT_FOUND", 404,
                "Photo not found", "The confirmation photo was not found.", Request.Path,
                traceId: HttpContext.TraceIdentifier));
        }

        Response.Headers.CacheControl = "private, no-store";
        return File(stream, order.ConfirmationPhotoContentType ?? "application/octet-stream");
    }
}

public class OrderConfirmationPhotoResponse
{
    public int OrderId { get; set; }
    public string PhotoUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}
