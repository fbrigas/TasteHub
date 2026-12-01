
using System;
using System.Linq;
using TasteHub.Data;
using TasteHub.Entities;

namespace TasteHub.Services;

public class RatingService
{
    private readonly TasteHubDbContext _context;

    public RatingService(TasteHubDbContext context)
    {
        _context = context;
    }

    public object GetRecipeRatings(int recipeId, int? userId)
    {
        var ratings = _context.Ratings
            .Where(r => r.RecipeId == recipeId);

        int ratingCount = ratings.Count();

        double averageRating = ratingCount > 0
            ? Math.Round(ratings.Average(r => (double)r.Value), 1)
            : 0;

        int? myRating = userId.HasValue
            ? ratings
                .Where(r => r.UserId == userId.Value)
                .Select(r => (int?)r.Value)
                .FirstOrDefault()
            : null;

        return new
        {
            averageRating,
            ratingCount,
            myRating
        };
    }

    public void SaveRating(int userId, int recipeId, int value)
    {
        if (value < 1 || value > 5)
        {
            throw new ArgumentException(
                "A avaliação deve estar entre 1 e 5 estrelas.");
        }

        var recipe = _context.Recipes
            .FirstOrDefault(r => r.Id == recipeId);

        if (recipe == null)
        {
            throw new KeyNotFoundException(
                "Receita não encontrada.");
        }

        if (recipe.Status != RecipeStatus.Approved)
        {
            throw new InvalidOperationException(
                "Só é possível avaliar receitas aprovadas.");
        }

        var existingRating = _context.Ratings
            .FirstOrDefault(r =>
                r.RecipeId == recipeId &&
                r.UserId == userId);

        if (existingRating != null)
        {
            existingRating.Value = value;
        }
        else
        {
            _context.Ratings.Add(new Rating
            {
                UserId = userId,
                RecipeId = recipeId,
                Value = value
            });
        }

        _context.SaveChanges();
    }
}
