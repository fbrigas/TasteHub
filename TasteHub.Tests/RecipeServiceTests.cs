
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TasteHub.Data;
using TasteHub.Entities;
using TasteHub.Services;

namespace TasteHub.Tests;

public class RecipeServiceTests
{
    private static TasteHubDbContext CreateContext(
        SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<TasteHubDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new TasteHubDbContext(options);
        context.Database.EnsureCreated();

        return context;
    }

    private static Recipe CreateTestRecipe(
        TasteHubDbContext context,
        RecipeStatus status)
    {
        // Criar utilizador para respeitar a chave estrangeira.
        var user = new User
        {
            Name = "Utilizador Teste",
            Email = $"teste-{Guid.NewGuid()}@tastehub.pt",
            PasswordHash = "hash-de-teste",
            Role = "User"
        };

        context.Users.Add(user);
        context.SaveChanges();

        // Criar receita associada ao utilizador.
        var recipe = new Recipe
        {
            Title = "Bolo de chocolate",
            UserId = user.Id,
            Status = status
        };

        context.Recipes.Add(recipe);
        context.SaveChanges();

        return recipe;
    }

    [Fact]
    public void SubmitRecipe_ReceitaDraft_PassaParaPending()
    {
        using var connection =
            new SqliteConnection("Data Source=:memory:");

        connection.Open();

        using var context = CreateContext(connection);

        var recipe = CreateTestRecipe(
            context,
            RecipeStatus.Draft);

        var service = new RecipeService(context);

        service.SubmitRecipe(recipe.Id);

        Assert.Equal(RecipeStatus.Pending, recipe.Status);
    }

    [Fact]
    public void SubmitRecipe_ReceitaApproved_LancaExcecao()
    {
        using var connection =
            new SqliteConnection("Data Source=:memory:");

        connection.Open();

        using var context = CreateContext(connection);

        var recipe = CreateTestRecipe(
            context,
            RecipeStatus.Approved);

        var service = new RecipeService(context);

        Assert.Throws<InvalidOperationException>(
            () => service.SubmitRecipe(recipe.Id));
    }

    [Fact]
    public void RejectRecipe_ReceitaPending_PassaParaRejected()
    {
        using var connection =
            new SqliteConnection("Data Source=:memory:");

        connection.Open();

        using var context = CreateContext(connection);

        var recipe = CreateTestRecipe(
            context,
            RecipeStatus.Pending);

        var service = new RecipeService(context);

        service.RejectRecipe(recipe.Id);

        Assert.Equal(RecipeStatus.Rejected, recipe.Status);
    }

    [Fact]
    public void ApproveRecipe_IngredientesAprovados_AprovaReceita()
    {
        using var connection =
            new SqliteConnection("Data Source=:memory:");

        connection.Open();

        using var context = CreateContext(connection);

        var recipe = CreateTestRecipe(
            context, RecipeStatus.Pending);

        var ingredient = new Ingredient
        {
            Name = "Farinha",
            Status = IngredientStatus.Approved
        };

        context.Ingredients.Add(ingredient);
        context.SaveChanges();

        context.RecipeIngredients.Add(new RecipeIngredient
        {
            RecipeId = recipe.Id,
            IngredientId = ingredient.Id,
            Quantity = 200m,
            Unit = "g"
        });

        context.SaveChanges();

        var service = new RecipeService(context);

        service.ApproveRecipe(recipe.Id);

        Assert.Equal(RecipeStatus.Approved, recipe.Status);
    }

    [Fact]
    public void ApproveRecipe_IngredientePendente_LancaExcecao()
    {
        using var connection =
            new SqliteConnection("Data Source=:memory:");

        connection.Open();

        using var context = CreateContext(connection);

        var recipe = CreateTestRecipe(
            context, RecipeStatus.Pending);

        var ingredient = new Ingredient
        {
            Name = "Ingrediente novo",
            Status = IngredientStatus.Pending
        };

        context.Ingredients.Add(ingredient);
        context.SaveChanges();

        context.RecipeIngredients.Add(new RecipeIngredient
        {
            RecipeId = recipe.Id,
            IngredientId = ingredient.Id,
            Quantity = 100m,
            Unit = "g"
        });

        context.SaveChanges();

        var service = new RecipeService(context);

        Assert.Throws<InvalidOperationException>(
            () => service.ApproveRecipe(recipe.Id));

        Assert.Equal(RecipeStatus.Pending, recipe.Status);
    }

}
