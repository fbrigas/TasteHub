using Microsoft.EntityFrameworkCore;
using TasteHub.Data;
using TasteHub.Entities;

namespace TasteHub.Services;

public class RecipeService
{
    private readonly TasteHubDbContext _context;

    public RecipeService(TasteHubDbContext context)
    {
        _context = context;
    }

    private IQueryable<Recipe> RecipesWithIngredients()
    {
        return _context.Recipes
            .Include(r => r.Ingredients)
                .ThenInclude(ri => ri.Ingredient)
            .Include(r => r.Ratings);
    }

    public List<Recipe> GetAllRecipes()
    {
        return RecipesWithIngredients().ToList();
    }

    public List<Recipe> GetApprovedRecipes()
    {
        return RecipesWithIngredients()
            .Where(r => r.Status == RecipeStatus.Approved)
            .ToList();
    }

    public List<Recipe> GetRecipesByUserId(int userId)
    {
        return RecipesWithIngredients()
            .Where(r => r.UserId == userId)
            .ToList();
    }

    public Recipe? GetRecipeById(int id)
    {
        return RecipesWithIngredients()
            .FirstOrDefault(r => r.Id == id);
    }

    // Deve corresponder aos valores de MEASUREMENT_UNITS no Angular.
    private static readonly HashSet<string> AllowedUnits = new(
        StringComparer.Ordinal)
    {
        "g", "kg", "mg", "ml", "L", "unidade(s)", "dúzia",
        "colher de chá", "colher de sopa", "chávena", "pitada",
        "fatia(s)", "dente(s)"
    };

    private static void ValidateQuantityAndUnit(
        RecipeIngredient item)
    {
        if (item.Quantity < 0.001m || item.Quantity > 999999m)
        {
            throw new ArgumentException(
                "A quantidade deve estar entre 0,001 e 999999.");
        }

        if (string.IsNullOrWhiteSpace(item.Unit))
        {
            throw new ArgumentException(
                "Seleciona uma unidade de medida.");
        }

        string unit = item.Unit.Trim();

        if (!AllowedUnits.Contains(unit))
        {
            throw new ArgumentException(
                $"A unidade de medida '{unit}' não é permitida. " +
                "Seleciona uma das unidades disponíveis na lista.");
        }

        item.Unit = unit;
    }

    private void ValidateIngredients(
        List<RecipeIngredient> ingredients,
        HashSet<int>? allowedPendingIds = null)
    {
        if (ingredients.Count == 0)
        {
            throw new ArgumentException(
                "Adiciona pelo menos um ingrediente.");
        }

        allowedPendingIds ??= new HashSet<int>();

        var existingIds = ingredients
            .Where(ri => ri.IngredientId > 0)
            .Select(ri => ri.IngredientId)
            .ToList();

        if (existingIds.Count != existingIds.Distinct().Count())
        {
            throw new ArgumentException(
                "A receita não pode conter ingredientes repetidos.");
        }

        var newNames = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var item in ingredients)
        {
            ValidateQuantityAndUnit(item);

            if (item.IngredientId > 0)
            {
                Ingredient? existing = _context.Ingredients
                    .FirstOrDefault(i =>
                        i.Id == item.IngredientId);

                if (existing == null)
                {
                    throw new ArgumentException(
                        $"O ingrediente com ID {item.IngredientId} não existe.");
                }

                bool isApproved =
                    existing.Status == IngredientStatus.Approved;

                bool isOwnPending =
                    existing.Status == IngredientStatus.Pending &&
                    allowedPendingIds.Contains(existing.Id);

                if (!isApproved && !isOwnPending)
                {
                    throw new ArgumentException(
                        $"O ingrediente '{existing.Name}' não pode ser utilizado.");
                }
            }
            else
            {
                if (item.Ingredient == null ||
                    string.IsNullOrWhiteSpace(item.Ingredient.Name))
                {
                    throw new ArgumentException(
                        "O nome do novo ingrediente é obrigatório.");
                }

                string name = item.Ingredient.Name.Trim();

                if (name.Length < 2 || name.Length > 100)
                {
                    throw new ArgumentException(
                        "O nome do ingrediente deve ter entre 2 e 100 caracteres.");
                }

                if (!newNames.Add(name))
                {
                    throw new ArgumentException(
                        $"O ingrediente '{name}' está repetido.");
                }

                bool exists = _context.Ingredients
                    .Any(i => i.Name.ToLower() == name.ToLower());

                if (exists)
                {
                    throw new ArgumentException(
                        $"O ingrediente '{name}' já existe. Seleciona-o na lista, se estiver aprovado.");
                }

                item.Ingredient.Name = name;
                item.Ingredient.Status = IngredientStatus.Pending;
            }
        }
    }

    public void AddRecipe(Recipe recipe)
    {
        if (string.IsNullOrWhiteSpace(recipe.Title))
        {
            throw new ArgumentException(
                "O título da receita é obrigatório.");
        }

        if (recipe.DurationInMinutes <= 0)
        {
            throw new ArgumentException(
                "A duração deve ser superior a zero.");
        }

        if (recipe.Ingredients == null)
        {
            throw new ArgumentException(
                "Adiciona pelo menos um ingrediente.");
        }

        ValidateIngredients(recipe.Ingredients);

        using var transaction = _context.Database.BeginTransaction();

        try
        {
            recipe.Status = RecipeStatus.Draft;
            recipe.Title = recipe.Title.Trim();

            _context.Recipes.Add(recipe);
            _context.SaveChanges();

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void UpdateRecipe(
    int id,
    Recipe updatedRecipe,
    List<RecipeIngredient>? updatedIngredients = null,
    bool isAdmin = false)

    {
        Recipe? existingRecipe = _context.Recipes
            .Include(r => r.Ingredients)
                .ThenInclude(ri => ri.Ingredient)
            .FirstOrDefault(r => r.Id == id);

        if (existingRecipe == null)
        {
            throw new KeyNotFoundException(
                "Receita não encontrada.");
        }

        if (!isAdmin &&
            existingRecipe.Status != RecipeStatus.Draft &&
            existingRecipe.Status != RecipeStatus.Rejected)
        {
            throw new InvalidOperationException(
                "Apenas receitas em rascunho ou rejeitadas podem ser editadas.");
        }

        if (string.IsNullOrWhiteSpace(updatedRecipe.Title))
        {
            throw new ArgumentException(
                "O título da receita é obrigatório.");
        }

        if (updatedRecipe.DurationInMinutes <= 0)
        {
            throw new ArgumentException(
                "A duração deve ser superior a zero.");
        }

        if (updatedIngredients != null)
        {
            var allowedPendingIds = existingRecipe.Ingredients
                .Where(ri =>
                    ri.Ingredient.Status == IngredientStatus.Pending)
                .Select(ri => ri.IngredientId)
                .ToHashSet();

            ValidateIngredients(
                updatedIngredients,
                allowedPendingIds);
        }

        // Impedir ingredientes novos pendentes em receitas aprovadas
        if (existingRecipe.Status == RecipeStatus.Approved &&
            updatedIngredients != null)
        {
            bool hasNewIngredients = updatedIngredients.Any(
                item => item.IngredientId <= 0);

            if (hasNewIngredients)
            {
                throw new InvalidOperationException(
                    "Não é possível adicionar ingredientes novos pendentes " +
                    "a uma receita aprovada. Aprova primeiro os ingredientes.");
            }
        }

        using var transaction = _context.Database.BeginTransaction();

        try
        {
            existingRecipe.Title = updatedRecipe.Title.Trim();
            existingRecipe.Description = updatedRecipe.Description;
            existingRecipe.Instructions = updatedRecipe.Instructions;
            existingRecipe.DurationInMinutes =
                updatedRecipe.DurationInMinutes;
            existingRecipe.Difficulty = updatedRecipe.Difficulty;
            existingRecipe.Category = updatedRecipe.Category;

            if (updatedIngredients != null)
            {
                var requestedIds = updatedIngredients
                    .Where(ri => ri.IngredientId > 0)
                    .Select(ri => ri.IngredientId)
                    .ToHashSet();

                // Remover apenas as associações que
                // deixaram de fazer parte da receita.
                var removedIngredients = existingRecipe.Ingredients
                    .Where(ri =>
                        !requestedIds.Contains(ri.IngredientId))
                    .ToList();

                _context.RecipeIngredients
                    .RemoveRange(removedIngredients);

                foreach (var item in updatedIngredients)
                {
                    if (item.IngredientId > 0)
                    {
                        RecipeIngredient? existingItem =
                            existingRecipe.Ingredients
                                .FirstOrDefault(ri =>
                                    ri.IngredientId == item.IngredientId);

                        if (existingItem != null)
                        {
                            // Atualizar a associação existente.
                            existingItem.Quantity = item.Quantity;
                            existingItem.Unit = item.Unit;
                        }
                        else
                        {
                            // Associar ingrediente aprovado
                            // que ainda não pertence à receita.
                            _context.RecipeIngredients.Add(
                                new RecipeIngredient
                                {
                                    RecipeId = id,
                                    IngredientId = item.IngredientId,
                                    Quantity = item.Quantity,
                                    Unit = item.Unit
                                });
                        }
                    }
                    else
                    {
                        // Criar uma sugestão pendente e
                        // associá-la à receita.
                        _context.RecipeIngredients.Add(
                            new RecipeIngredient
                            {
                                RecipeId = id,
                                Ingredient = new Ingredient
                                {
                                    Name = item.Ingredient!.Name.Trim(),
                                    Status = IngredientStatus.Pending
                                },
                                Quantity = item.Quantity,
                                Unit = item.Unit
                            });
                    }
                }
            }

            _context.SaveChanges();
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }


    public void DeleteRecipe(int id)
    {
        Recipe? recipe = _context.Recipes.Find(id);

        if (recipe == null)
        {
            throw new KeyNotFoundException(
                "Receita não encontrada.");
        }

        using var transaction = _context.Database.BeginTransaction();

        try
        {
            // Eliminar os comentários associados à receita.
            _context.Comments.RemoveRange(
                _context.Comments.Where(c => c.RecipeId == id)
            );

            // Eliminar os favoritos associados à receita.
            _context.Favorites.RemoveRange(
                _context.Favorites.Where(f => f.RecipeId == id)
            );

            // Eliminar as avaliações associadas à receita.
            _context.Ratings.RemoveRange(
                _context.Ratings.Where(r => r.RecipeId == id)
            );

            // Eliminar as associações entre a receita e os ingredientes.
            // Os ingredientes propriamente ditos são preservados.
            _context.RecipeIngredients.RemoveRange(
                _context.RecipeIngredients.Where(ri => ri.RecipeId == id)
            );

            // Eliminar a receita.
            _context.Recipes.Remove(recipe);

            // Guardar todas as alterações.
            _context.SaveChanges();

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }


    public void SubmitRecipe(int id)
    {
        Recipe? recipe = _context.Recipes.Find(id);

        if (recipe == null)
        {
            throw new KeyNotFoundException(
                "Receita não encontrada.");
        }

        if (recipe.Status != RecipeStatus.Draft &&
            recipe.Status != RecipeStatus.Rejected)
        {
            throw new InvalidOperationException(
                "Esta receita não pode ser submetida neste estado.");
        }

        recipe.Status = RecipeStatus.Pending;
        _context.SaveChanges();
    }

    public void ApproveRecipe(int id)
    {
        Recipe? recipe = RecipesWithIngredients()
            .FirstOrDefault(r => r.Id == id);

        if (recipe == null)
        {
            throw new KeyNotFoundException(
                "Receita não encontrada.");
        }

        if (recipe.Status != RecipeStatus.Pending)
        {
            throw new InvalidOperationException(
                "Apenas receitas pendentes podem ser aprovadas.");
        }

        var unapprovedIngredients = recipe.Ingredients
            .Where(ri =>
                ri.Ingredient.Status != IngredientStatus.Approved)
            .Select(ri => ri.Ingredient.Name)
            .ToList();

        if (unapprovedIngredients.Count > 0)
        {
            throw new InvalidOperationException(
                "Não é possível aprovar esta receita. " +
                "Existem ingredientes pendentes ou rejeitados: " +
                string.Join(", ", unapprovedIngredients));
        }

        recipe.Status = RecipeStatus.Approved;
        _context.SaveChanges();
    }

    public void RejectRecipe(int id)
    {
        Recipe? recipe = _context.Recipes.Find(id);

        if (recipe == null)
        {
            throw new KeyNotFoundException(
                "Receita não encontrada.");
        }

        if (recipe.Status != RecipeStatus.Pending)
        {
            throw new InvalidOperationException(
                "Apenas receitas pendentes podem ser rejeitadas.");
        }

        recipe.Status = RecipeStatus.Rejected;
        _context.SaveChanges();
    }

    public void UpdateRecipeImage(
        int id,
        string imageUrl,
        bool isAdmin = false)
    {
        Recipe? recipe = _context.Recipes.Find(id);

        if (recipe == null)
        {
            throw new KeyNotFoundException(
                "Receita não encontrada.");
        }

        if (!isAdmin &&
            recipe.Status != RecipeStatus.Draft &&
            recipe.Status != RecipeStatus.Rejected)
        {
            throw new InvalidOperationException(
                "A fotografia só pode ser alterada em receitas em rascunho ou rejeitadas.");
        }

        recipe.ImageUrl = imageUrl;

        _context.SaveChanges();
    }
}
