
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TasteHub.Data;
using TasteHub.Entities;

namespace TasteHub.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAdminAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        using IServiceScope scope = services.CreateScope();

        TasteHubDbContext context =
            scope.ServiceProvider.GetRequiredService<TasteHubDbContext>();

        string? email = configuration["SeedAdmin:Email"];
        string? password = configuration["SeedAdmin:Password"];

        if (!string.IsNullOrWhiteSpace(email) &&
            !string.IsNullOrWhiteSpace(password))
        {
            email = email.Trim().ToLowerInvariant();

            bool adminExists = await context.Users
                .AnyAsync(user => user.Role == "Admin");

            if (!adminExists)
            {
                bool emailExists = await context.Users
                    .AnyAsync(user => user.Email == email);

                if (emailExists)
                {
                    throw new InvalidOperationException(
                        "O email do administrador já pertence a outro utilizador."
                    );
                }

                User admin = new User
                {
                    Name = "Administrador TasteHub",
                    Email = email,
                    Role = "Admin",
                    IsBlocked = false
                };

                PasswordHasher<User> hasher = new();

                admin.PasswordHash =
                    hasher.HashPassword(admin, password);

                context.Users.Add(admin);
                await context.SaveChangesAsync();
            }
        }

        await SeedRecipesAsync(context);
    }

    private static async Task SeedRecipesAsync(
        TasteHubDbContext context)
    {
        User? admin = await context.Users
            .FirstOrDefaultAsync(user => user.Role == "Admin");

        if (admin == null)
        {
            return;
        }

        var recipes = new[]
        {
            new
            {
                Title = "Bacalhau com Natas",
                Description = "Um clássico português, cremoso e reconfortante.",
                Instructions =
                    "Coza o bacalhau e desfie-o. " +
                    "Corte as batatas em cubos e frite-as. " +
                    "Refogue a cebola e o alho em azeite. " +
                    "Junte o bacalhau, as batatas e as natas. " +
                    "Coloque num tabuleiro e leve ao forno a 200 ºC durante 20 minutos.",
                Duration = 60,
                Category = RecipeCategory.MainCourse,
                Difficulty = DifficultyLevel.Medium,
                Ingredients = new (string Name, decimal Quantity, string Unit)[]
                {
                    ("Bacalhau", 500m, "g"),
                    ("Batata", 600m, "g"),
                    ("Cebola", 1m, "unidade(s)"),
                    ("Alho", 2m, "dente(s)"),
                    ("Natas", 400m, "ml"),
                    ("Azeite", 2m, "colher de sopa")
                }
            },
            new
            {
                Title = "Esparguete à Bolonhesa",
                Description = "Massa com molho de tomate e carne picada.",
                Instructions =
                    "Coza o esparguete em água com sal. " +
                    "Refogue a cebola e o alho em azeite. " +
                    "Junte a carne picada e deixe cozinhar. " +
                    "Acrescente o tomate e cozinhe durante 20 minutos. " +
                    "Sirva o molho sobre a massa.",
                Duration = 40,
                Category = RecipeCategory.MainCourse,
                Difficulty = DifficultyLevel.Easy,
                Ingredients = new (string, decimal, string)[]
                {
                    ("Esparguete", 400m, "g"),
                    ("Carne picada", 500m, "g"),
                    ("Tomate", 400m, "g"),
                    ("Cebola", 1m, "unidade(s)"),
                    ("Alho", 2m, "dente(s)"),
                    ("Azeite", 2m, "colher de sopa")
                }
            },
            new
            {
                Title = "Frango Assado com Batatas",
                Description = "Frango dourado no forno com batatas aromáticas.",
                Instructions =
                    "Tempere o frango com alho, sal e azeite. " +
                    "Disponha-o num tabuleiro com as batatas cortadas. " +
                    "Leve ao forno a 190 ºC durante aproximadamente 60 minutos, " +
                    "virando o frango a meio da confeção.",
                Duration = 75,
                Category = RecipeCategory.MainCourse,
                Difficulty = DifficultyLevel.Easy,
                Ingredients = new (string, decimal, string)[]
                {
                    ("Frango", 1m, "kg"),
                    ("Batata", 800m, "g"),
                    ("Alho", 3m, "dente(s)"),
                    ("Azeite", 3m, "colher de sopa"),
                    ("Sal", 1m, "pitada")
                }
            },
            new
            {
                Title = "Sopa de Legumes",
                Description = "Uma sopa nutritiva e simples de preparar.",
                Instructions =
                    "Descasque e corte os legumes. " +
                    "Coloque-os numa panela com água e sal. " +
                    "Coza durante 25 minutos e triture até obter um creme. " +
                    "Finalize com um fio de azeite.",
                Duration = 35,
                Category = RecipeCategory.Soup,
                Difficulty = DifficultyLevel.Easy,
                Ingredients = new (string, decimal, string)[]
                {
                    ("Batata", 300m, "g"),
                    ("Cenoura", 3m, "unidade(s)"),
                    ("Cebola", 1m, "unidade(s)"),
                    ("Curgete", 1m, "unidade(s)"),
                    ("Azeite", 1m, "colher de sopa"),
                    ("Sal", 1m, "pitada")
                }
            },
            new
            {
                Title = "Bruschetta de Tomate",
                Description = "Entrada italiana com tomate fresco e manjericão.",
                Instructions =
                    "Torre as fatias de pão. " +
                    "Corte o tomate em cubos e misture com azeite e manjericão. " +
                    "Esfregue alho no pão torrado e distribua o tomate por cima.",
                Duration = 15,
                Category = RecipeCategory.Starter,
                Difficulty = DifficultyLevel.Easy,
                Ingredients = new (string, decimal, string)[]
                {
                    ("Pão", 4m, "fatia(s)"),
                    ("Tomate", 3m, "unidade(s)"),
                    ("Alho", 1m, "dente(s)"),
                    ("Azeite", 2m, "colher de sopa"),
                    ("Manjericão", 6m, "unidade(s)")
                }
            },
            new
            {
                Title = "Mousse de Chocolate",
                Description = "Sobremesa cremosa com sabor intenso a chocolate.",
                Instructions =
                    "Derreta o chocolate em banho-maria. " +
                    "Separe as gemas das claras. " +
                    "Misture as gemas com o chocolate arrefecido. " +
                    "Bata as claras em castelo e envolva delicadamente. " +
                    "Leve ao frigorífico durante pelo menos 3 horas.",
                Duration = 20,
                Category = RecipeCategory.Dessert,
                Difficulty = DifficultyLevel.Easy,
                Ingredients = new (string, decimal, string)[]
                {
                    ("Chocolate", 200m, "g"),
                    ("Ovo", 4m, "unidade(s)"),
                    ("Açúcar", 60m, "g")
                }
            },
            new
            {
                Title = "Pastéis de Nata",
                Description = "Pastéis portugueses com massa folhada e creme de ovos.",
                Instructions =
                    "Forre formas pequenas com massa folhada. " +
                    "Aqueça o leite com a farinha e o açúcar até engrossar. " +
                    "Retire do lume e incorpore as gemas. " +
                    "Distribua o creme pelas formas e leve ao forno bem quente, " +
                    "a 250 ºC, até dourar.",
                Duration = 50,
                Category = RecipeCategory.Dessert,
                Difficulty = DifficultyLevel.Hard,
                Ingredients = new (string, decimal, string)[]
                {
                    ("Massa folhada", 300m, "g"),
                    ("Leite", 500m, "ml"),
                    ("Açúcar", 200m, "g"),
                    ("Farinha", 40m, "g"),
                    ("Gema de ovo", 6m, "unidade(s)")
                }
            },
            new
            {
                Title = "Panquecas de Banana e Aveia",
                Description = "Panquecas simples e ideais para o pequeno-almoço.",
                Instructions =
                    "Esmague a banana com um garfo. " +
                    "Misture com os ovos e a aveia. " +
                    "Aqueça uma frigideira antiaderente e cozinhe pequenas porções " +
                    "da massa durante cerca de 2 minutos de cada lado.",
                Duration = 15,
                Category = RecipeCategory.Snack,
                Difficulty = DifficultyLevel.Easy,
                Ingredients = new (string, decimal, string)[]
                {
                    ("Banana", 2m, "unidade(s)"),
                    ("Ovo", 2m, "unidade(s)"),
                    ("Aveia", 100m, "g")
                }
            },
            new
            {
                Title = "Batido de Morango e Banana",
                Description = "Bebida fresca e naturalmente doce.",
                Instructions =
                    "Lave os morangos e descasque a banana. " +
                    "Coloque todos os ingredientes num liquidificador. " +
                    "Triture até obter uma mistura cremosa e sirva fresco.",
                Duration = 5,
                Category = RecipeCategory.Drink,
                Difficulty = DifficultyLevel.Easy,
                Ingredients = new (string, decimal, string)[]
                {
                    ("Morango", 200m, "g"),
                    ("Banana", 1m, "unidade(s)"),
                    ("Leite", 250m, "ml")
                }
            },
            new
            {
                Title = "Risoto de Cogumelos",
                Description = "Arroz cremoso com cogumelos e queijo parmesão.",
                Instructions =
                    "Refogue a cebola e os cogumelos em azeite. " +
                    "Junte o arroz e envolva. " +
                    "Acrescente o caldo quente gradualmente, mexendo sempre. " +
                    "Quando o arroz estiver cremoso, envolva a manteiga e o parmesão.",
                Duration = 45,
                Category = RecipeCategory.MainCourse,
                Difficulty = DifficultyLevel.Medium,
                Ingredients = new (string, decimal, string)[]
                {
                    ("Arroz arbóreo", 300m, "g"),
                    ("Cogumelos", 250m, "g"),
                    ("Cebola", 1m, "unidade(s)"),
                    ("Caldo de legumes", 1m, "L"),
                    ("Manteiga", 30m, "g"),
                    ("Queijo parmesão", 60m, "g")
                }
            }
        };

        // Caminhos das imagens guardadas em wwwroot/images/recipes.
        var recipeImages = new Dictionary<string, string>
        {
            ["Bacalhau com Natas"] =
                "/images/recipes/bacalhau-com-natas.jpg",

            ["Esparguete à Bolonhesa"] =
                "/images/recipes/esparguete-bolonhesa.jpg",

            ["Frango Assado com Batatas"] =
                "/images/recipes/frango-assado.jpg",

            ["Sopa de Legumes"] =
                "/images/recipes/sopa-legumes.jpg",

            ["Bruschetta de Tomate"] =
                "/images/recipes/bruschetta.jpg",

            ["Mousse de Chocolate"] =
                "/images/recipes/mousse-chocolate.jpg",

            ["Pastéis de Nata"] =
                "/images/recipes/pasteis-nata.jpg",

            ["Panquecas de Banana e Aveia"] =
                "/images/recipes/panquecas-banana.jpg",

            ["Batido de Morango e Banana"] =
                "/images/recipes/batido-morango.jpg",

            ["Risoto de Cogumelos"] =
                "/images/recipes/risoto-cogumelos.jpg"
        };

        foreach (var recipeData in recipes)
        {
            string imageUrl = recipeImages[recipeData.Title];

            // Procurar receita existente do administrador.
            Recipe? existingRecipe = await context.Recipes
                .FirstOrDefaultAsync(recipe =>
                    recipe.Title == recipeData.Title &&
                    recipe.UserId == admin.Id
                );

            if (existingRecipe != null)
            {
                if (string.IsNullOrWhiteSpace(existingRecipe.ImageUrl) ||
                    existingRecipe.ImageUrl.StartsWith("/images/recipes/"))
                {
                    existingRecipe.ImageUrl = imageUrl;
                    await context.SaveChangesAsync();
                }

                continue;
            }

            // Criar receita nova com fotografia.
            Recipe recipe = new Recipe
            {
                Title = recipeData.Title,
                Description = recipeData.Description,
                Instructions = recipeData.Instructions,
                DurationInMinutes = recipeData.Duration,
                Category = recipeData.Category,
                Difficulty = recipeData.Difficulty,
                UserId = admin.Id,
                Status = RecipeStatus.Approved,
                ImageUrl = imageUrl
            };

            foreach (var ingredientData in recipeData.Ingredients)
            {
                Ingredient? ingredient = await context.Ingredients
                    .FirstOrDefaultAsync(
                        item => item.Name == ingredientData.Name
                    );

                if (ingredient == null)
                {
                    ingredient = new Ingredient
                    {
                        Name = ingredientData.Name,
                        Status = IngredientStatus.Approved
                    };

                    context.Ingredients.Add(ingredient);
                    await context.SaveChangesAsync();
                }

                recipe.Ingredients.Add(new RecipeIngredient
                {
                    IngredientId = ingredient.Id,
                    Quantity = ingredientData.Quantity,
                    Unit = ingredientData.Unit
                });
            }

            context.Recipes.Add(recipe);
            await context.SaveChangesAsync();
        }
    }
}
