
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TasteHub.Services;


namespace TasteHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RatingsController : ControllerBase
{
    private readonly RatingService _ratingService;

    public RatingsController(RatingService ratingService)
    {
        _ratingService = ratingService;
    }

    private int? GetCurrentUserId()
    {
        string? claim = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(claim, out int userId)
            ? userId
            : null;
    }

    // GET: api/ratings/recipe/5
    [HttpGet("recipe/{recipeId:int}")]
    public IActionResult GetRecipeRatings(int recipeId)
    {
        var result = _ratingService.GetRecipeRatings(
            recipeId,
            GetCurrentUserId());

        return Ok(result);
    }

    // POST: api/ratings/recipe/5
    [Authorize]
    [HttpPost("recipe/{recipeId:int}")]
    public IActionResult SaveRating(
        int recipeId,
        [FromBody] SaveRatingRequest request)
    {
        int? userId = GetCurrentUserId();

        if (userId == null)
            return Unauthorized();

        try
        {
            _ratingService.SaveRating(
                userId.Value,
                recipeId,
                request.Value);

            return Ok(new
            {
                message = "Avaliação guardada com sucesso."
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}

public class SaveRatingRequest
{
    public int Value { get; set; }
}
