
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TasteHub.Services;

namespace TasteHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CommentsController : ControllerBase
{
    private readonly CommentService _commentService;

    public CommentsController(CommentService commentService)
    {
        _commentService = commentService;
    }

    private int? GetCurrentUserId()
    {
        string? claim = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(claim, out int userId)
            ? userId
            : null;
    }

    // GET: api/comments/recipe/5
    [HttpGet("recipe/{recipeId:int}")]
    public IActionResult GetRecipeComments(int recipeId)
    {
        var comments = _commentService
            .GetCommentsByRecipe(recipeId)
            .Select(c => new
            {
                c.Id,
                c.RecipeId,
                c.UserId,
                UserName = c.User.Name,
                c.Content,
                c.CreatedAt
            })
            .ToList();

        return Ok(comments);
    }

    // POST: api/comments/recipe/5
    [Authorize]
    [HttpPost("recipe/{recipeId:int}")]
    public IActionResult AddComment(
        int recipeId,
        [FromBody] CreateCommentRequest request)
    {
        int? userId = GetCurrentUserId();

        if (userId == null)
            return Unauthorized();

        try
        {
            var comment = _commentService.AddComment(
                userId.Value,
                recipeId,
                request.Content ?? string.Empty);

            return Ok(new
            {
                comment.Id,
                comment.RecipeId,
                comment.UserId,
                comment.Content,
                comment.CreatedAt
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

    // DELETE: api/comments/5
    [Authorize]
    [HttpDelete("{commentId:int}")]
    public IActionResult DeleteComment(int commentId)
    {
        int? userId = GetCurrentUserId();

        if (userId == null)
            return Unauthorized();

        try
        {
            _commentService.DeleteComment(
                commentId,
                userId.Value,
                User.IsInRole("Admin"));

            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
    }
}

public class CreateCommentRequest
{
    public string Content { get; set; } = string.Empty;
}
