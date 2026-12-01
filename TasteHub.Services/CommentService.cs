
using Microsoft.EntityFrameworkCore;
using TasteHub.Data;
using TasteHub.Entities;

namespace TasteHub.Services;

public class CommentService
{
    private readonly TasteHubDbContext _context;

    public CommentService(TasteHubDbContext context)
    {
        _context = context;
    }

    public List<Comment> GetCommentsByRecipe(int recipeId)
    {
        return _context.Comments
            .AsNoTracking()
            .Include(c => c.User)
            .Where(c => c.RecipeId == recipeId &&
                c.Recipe.Status == RecipeStatus.Approved)
            .OrderByDescending(c => c.CreatedAt)
            .ToList();
    }

    public Comment AddComment(int userId, int recipeId, string content)
    {
        if (string.IsNullOrWhiteSpace(content) ||
            content.Trim().Length > 1000)
        {
            throw new InvalidOperationException(
                "O comentário deve ter entre 1 e 1000 caracteres.");
        }

        bool recipeExists = _context.Recipes.Any(r =>
            r.Id == recipeId &&
            r.Status == RecipeStatus.Approved);

        if (!recipeExists)
        {
            throw new KeyNotFoundException(
                "Receita aprovada não encontrada.");
        }

        var comment = new Comment
        {
            UserId = userId,
            RecipeId = recipeId,
            Content = content.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Comments.Add(comment);
        _context.SaveChanges();

        return comment;
    }

    public void DeleteComment(int commentId, int userId, bool isAdmin)
    {
        var comment = _context.Comments
            .FirstOrDefault(c => c.Id == commentId);

        if (comment == null)
        {
            throw new KeyNotFoundException(
                "Comentário não encontrado.");
        }

        if (comment.UserId != userId && !isAdmin)
        {
            throw new UnauthorizedAccessException(
                "Não tens permissão para eliminar este comentário.");
        }

        _context.Comments.Remove(comment);
        _context.SaveChanges();
    }
}
