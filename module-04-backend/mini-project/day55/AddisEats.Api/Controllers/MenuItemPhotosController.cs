using AddisEats.Api.Authorization;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/menu-items")]
public class MenuItemPhotosController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;
    private readonly IAuthorizationService _authorizationService;
    private readonly PhotoService _photoService;
    private readonly IFileStorage _fileStorage;

    public MenuItemPhotosController(
        IRestaurantService restaurantService,
        IAuthorizationService authorizationService,
        PhotoService photoService,
        IFileStorage fileStorage)
    {
        _restaurantService = restaurantService;
        _authorizationService = authorizationService;
        _photoService = photoService;
        _fileStorage = fileStorage;
    }

    /// <summary>Upload or replace a menu item's photo.</summary>
    [HttpPost("{id:int}/photo")]
    [Authorize(Policy = "VerifiedRestaurant")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [ProducesResponseType(typeof(MenuItemPhotoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Upload(int id, [FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        var menuItemResult = _restaurantService.GetMenuItem(id);
        if (!menuItemResult.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(menuItemResult.Error!, Request.Path,
                HttpContext.TraceIdentifier));
        }

        var menuItem = menuItemResult.Value!;
        var restaurantResult = _restaurantService.GetById(menuItem.RestaurantId);
        if (!restaurantResult.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(restaurantResult.Error!, Request.Path,
                HttpContext.TraceIdentifier));
        }

        var ownerCheck = await _authorizationService.AuthorizeAsync(
            User, restaurantResult.Value!, new RestaurantOwnerRequirement());
        if (!ownerCheck.Succeeded)
        {
            return Forbid();
        }

        var photoResult = await _photoService.SaveAsync(file, cancellationToken);
        if (!photoResult.IsSuccess)
        {
            return StatusCode(photoResult.Error!.Status,
                ApiProblemDetails.FromError(photoResult.Error, Request.Path, HttpContext.TraceIdentifier));
        }

        var oldName = menuItem.PhotoStoredName;
        var photo = photoResult.Value!;
        menuItem.PhotoStoredName = photo.StoredName;
        menuItem.PhotoOriginalName = photo.OriginalName;
        menuItem.PhotoContentType = photo.ContentType;

        if (oldName != null)
        {
            await _fileStorage.DeleteAsync(oldName, cancellationToken);
        }

        var response = new MenuItemPhotoResponse
        {
            MenuItemId = menuItem.Id,
            PhotoUrl = $"/api/v1/menu-items/{menuItem.Id}/photo",
            FileName = photo.OriginalName
        };
        return CreatedAtAction(nameof(GetPhoto), new { id }, response);
    }

    /// <summary>Read a menu item's public photo.</summary>
    [HttpGet("{id:int}/photo")]
    [AllowAnonymous]
    [Produces("image/jpeg", "image/png", "image/webp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPhoto(int id, CancellationToken cancellationToken)
    {
        var menuItemResult = _restaurantService.GetMenuItem(id);
        if (!menuItemResult.IsSuccess || menuItemResult.Value!.PhotoStoredName == null)
        {
            return NotFound(ApiProblemDetails.Create("PHOTO_NOT_FOUND", 404,
                "Photo not found", "The menu photo was not found.", Request.Path,
                traceId: HttpContext.TraceIdentifier));
        }

        var menuItem = menuItemResult.Value;
        var stream = await _fileStorage.OpenAsync(menuItem.PhotoStoredName, cancellationToken);
        if (stream == null)
        {
            return NotFound(ApiProblemDetails.Create("PHOTO_NOT_FOUND", 404,
                "Photo not found", "The menu photo was not found.", Request.Path,
                traceId: HttpContext.TraceIdentifier));
        }

        Response.Headers.CacheControl = "public, max-age=604800";
        return File(stream, menuItem.PhotoContentType ?? "application/octet-stream");
    }
}

public class MenuItemPhotoResponse
{
    public int MenuItemId { get; set; }
    public string PhotoUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}
