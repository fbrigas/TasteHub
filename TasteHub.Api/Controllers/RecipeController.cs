
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using TasteHub.Services;
using TasteHub.Entities;
using TasteHub.Api.DTOs;

namespace TasteHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecipesController : ControllerBase
{
    private readonly RecipeService _recipeService;
    private readonly IWebHostEnvironment _environment;

    public RecipesController(
        RecipeService recipeService,
        IWebHostEnvironment environment)
    {
        _recipeService = recipeService;
        _environment = environment;
    }

    // GET: api/recipes
    [HttpGet]
    public IActionResult GetAll()
    {
        var recipes = User.IsInRole("Admin")
            ? _recipeService.GetAllRecipes()
            : _recipeService.GetApprovedRecipes();

        List<RecipeResponseDto> dtos = new();

        foreach (Recipe recipe in recipes)
        {
            RecipeResponseDto dto = new()
            {
                Id = recipe.Id,
                Title = recipe.Title,
                Description = recipe.Description,
                Instructions = recipe.Instructions,
                DurationInMinutes = recipe.DurationInMinutes,
                Difficulty = recipe.Difficulty,
                Category = recipe.Category,
                Status = recipe.Status,
                UserId = recipe.UserId,
                ImageUrl = recipe.ImageUrl,

                AverageRating = recipe.Ratings.Any()
                    ? Math.Round(recipe.Ratings.Average(r => r.Value), 1)
                    : 0,

                RatingCount = recipe.Ratings.Count,

                Ingredients = recipe.Ingredients
                    .Select(ri => new RecipeIngredientResponseDto
                    {
                        IngredientId = ri.IngredientId,
                        Name = ri.Ingredient.Name,
                        Quantity = ri.Quantity,
                        Unit = ri.Unit
                    })
                    .ToList()
            };

            dtos.Add(dto);
        }

        return Ok(dtos);
    }

    // GET: api/recipes/my
    [Authorize]
    [HttpGet("my")]
    public IActionResult GetMyRecipes()
    {
        string? userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdClaim, out int userId))
            return Unauthorized();

        List<Recipe> recipes =
            _recipeService.GetRecipesByUserId(userId);

        List<RecipeResponseDto> dtos = new();

        foreach (Recipe recipe in recipes)
        {
            RecipeResponseDto dto = new()
            {
                Id = recipe.Id,
                Title = recipe.Title,
                Description = recipe.Description,
                Instructions = recipe.Instructions,
                DurationInMinutes = recipe.DurationInMinutes,
                Difficulty = recipe.Difficulty,
                Category = recipe.Category,
                Status = recipe.Status,
                UserId = recipe.UserId,
                ImageUrl = recipe.ImageUrl,

                AverageRating = recipe.Ratings.Any()
                    ? Math.Round(recipe.Ratings.Average(r => r.Value), 1)
                    : 0,

                RatingCount = recipe.Ratings.Count,

                Ingredients = recipe.Ingredients
                    .Select(ri => new RecipeIngredientResponseDto
                    {
                        IngredientId = ri.IngredientId,
                        Name = ri.Ingredient.Name,
                        Quantity = ri.Quantity,
                        Unit = ri.Unit
                    })
                    .ToList()
            };

            dtos.Add(dto);
        }

        return Ok(dtos);
    }

    // GET: api/recipes/{id}
    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        Recipe? recipe = _recipeService.GetRecipeById(id);

        if (recipe == null)
            return NotFound();

        bool isApproved =
            recipe.Status == RecipeStatus.Approved;

        bool isAdmin = User.IsInRole("Admin");

        string? userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        bool isAuthor =
            int.TryParse(userIdClaim, out int userId)
            && recipe.UserId == userId;

        if (!isApproved && !isAdmin && !isAuthor)
            return NotFound();

        RecipeResponseDto dto = new()
        {
            Id = recipe.Id,
            Title = recipe.Title,
            Description = recipe.Description,
            Instructions = recipe.Instructions,
            DurationInMinutes = recipe.DurationInMinutes,
            Difficulty = recipe.Difficulty,
            Category = recipe.Category,
            Status = recipe.Status,
            UserId = recipe.UserId,
            ImageUrl = recipe.ImageUrl,

            AverageRating = recipe.Ratings.Any()
                ? Math.Round(recipe.Ratings.Average(r => r.Value), 1)
                : 0,

            RatingCount = recipe.Ratings.Count,

            Ingredients = recipe.Ingredients
                .Select(ri => new RecipeIngredientResponseDto
                {
                    IngredientId = ri.IngredientId,
                    Name = ri.Ingredient.Name,
                    Quantity = ri.Quantity,
                    Unit = ri.Unit
                })
                .ToList()
        };

        return Ok(dto);
    }

    // POST: api/recipes
    [Authorize]
    [HttpPost]
    public IActionResult Create(CreateRecipeDto dto)
    {
        string? userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdClaim, out int userId))
        {
            return Unauthorized(new
            {
                message = "Não foi possível identificar o utilizador."
            });
        }

        var ingredients = dto.Ingredients
            .Select(item => new RecipeIngredient
            {
                IngredientId = item.IngredientId,
                Quantity = item.Quantity,
                Unit = item.Unit
            })
            .ToList();

        foreach (var item in dto.NewIngredients)
        {
            ingredients.Add(new RecipeIngredient
            {
                Ingredient = new Ingredient
                {
                    Name = item.Name.Trim(),
                    Status = IngredientStatus.Pending
                },
                Quantity = item.Quantity,
                Unit = item.Unit
            });
        }

        Recipe recipe = new()
        {
            Title = dto.Title,
            Description = dto.Description,
            Instructions = dto.Instructions,
            DurationInMinutes = dto.DurationInMinutes,
            Difficulty = dto.Difficulty,
            Category = dto.Category,
            UserId = userId,
            Status = RecipeStatus.Draft,
            Ingredients = ingredients
        };

        try
        {
            _recipeService.AddRecipe(recipe);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        RecipeResponseDto responseDto = new()
        {
            Id = recipe.Id,
            Title = recipe.Title,
            Description = recipe.Description,
            Instructions = recipe.Instructions,
            DurationInMinutes = recipe.DurationInMinutes,
            Difficulty = recipe.Difficulty,
            Category = recipe.Category,
            Status = recipe.Status,
            UserId = recipe.UserId,
            ImageUrl = recipe.ImageUrl,

            Ingredients = recipe.Ingredients
                .Select(ri => new RecipeIngredientResponseDto
                {
                    IngredientId = ri.IngredientId,
                    Name = ri.Ingredient.Name,
                    Quantity = ri.Quantity,
                    Unit = ri.Unit
                })
                .ToList()
        };

        return CreatedAtAction(
            nameof(GetById),
            new { id = recipe.Id },
            responseDto
        );
    }

    // POST: api/recipes/{id}/image
    [Authorize]
    [HttpPost("{id}/image")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage(
        int id,
        [FromForm] IFormFile file)
    {
        Recipe? recipe = _recipeService.GetRecipeById(id);

        if (recipe == null)
        {
            return NotFound(new
            {
                message = "Receita não encontrada."
            });
        }

        string? userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdClaim, out int userId))
            return Unauthorized();

        bool isAuthor = recipe.UserId == userId;
        bool isAdmin = User.IsInRole("Admin");

        // Apenas o autor ou o administrador podem alterar a fotografia.
        if (!isAuthor && !isAdmin)
        {
            return Forbid();
        }

        // O autor normal só pode alterar rascunhos ou rejeitadas.
        // O administrador pode alterar receitas em qualquer estado.
        if (!isAdmin &&
            recipe.Status != RecipeStatus.Draft &&
            recipe.Status != RecipeStatus.Rejected)
        {
            return Conflict(new
            {
                message = "A fotografia só pode ser alterada em receitas em rascunho ou rejeitadas."
            });
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                message = "Seleciona uma fotografia."
            });
        }

        if (file.Length > 5 * 1024 * 1024)
        {
            return BadRequest(new
            {
                message = "A fotografia não pode ultrapassar 5 MB."
            });
        }

        string extension =
            Path.GetExtension(file.FileName).ToLowerInvariant();

        string[] allowedExtensions =
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest(new
            {
                message = "Apenas são permitidas imagens JPG, PNG ou WebP."
            });
        }

        // Verificar a assinatura do ficheiro.
        byte[] header = new byte[12];

        await using (var stream = file.OpenReadStream())
        {
            int read = 0;

            while (read < header.Length)
            {
                int bytesRead = await stream.ReadAsync(
                    header.AsMemory(
                        read,
                        header.Length - read));

                if (bytesRead == 0)
                    break;

                read += bytesRead;
            }

            bool isJpeg = read >= 3 &&
                header[0] == 0xFF &&
                header[1] == 0xD8 &&
                header[2] == 0xFF;

            bool isPng = read >= 8 &&
                header.AsSpan(0, 8).SequenceEqual(
                    new byte[]
                    {
                        137, 80, 78, 71, 13, 10, 26, 10
                    });

            bool isWebp = read >= 12 &&
                System.Text.Encoding.ASCII
                    .GetString(header, 0, 4) == "RIFF" &&
                System.Text.Encoding.ASCII
                    .GetString(header, 8, 4) == "WEBP";

            bool validFormat = extension switch
            {
                ".jpg" or ".jpeg" => isJpeg,
                ".png" => isPng,
                ".webp" => isWebp,
                _ => false
            };

            if (!validFormat)
            {
                return BadRequest(new
                {
                    message = "O ficheiro não corresponde a um formato de imagem válido."
                });
            }
        }

        string webRoot = _environment.WebRootPath
            ?? Path.Combine(
                _environment.ContentRootPath,
                "wwwroot");

        string uploadFolder = Path.Combine(
            webRoot,
            "uploads",
            "recipes");

        Directory.CreateDirectory(uploadFolder);

        string fileName =
            $"{Guid.NewGuid():N}{extension}";

        string filePath =
            Path.Combine(uploadFolder, fileName);

        string imageUrl =
            $"/uploads/recipes/{fileName}";

        try
        {
            await using (var stream = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write))
            {
                await file.CopyToAsync(stream);
            }

            _recipeService.UpdateRecipeImage(
                id,
                imageUrl,
                isAdmin);
        }
        catch
        {
            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);

            throw;
        }

        return Ok(new
        {
            message = "Fotografia carregada com sucesso.",
            imageUrl
        });
    }

    // POST: api/recipes/{id}/submit
    [Authorize]
    [HttpPost("{id}/submit")]
    public IActionResult Submit(int id)
    {
        Recipe? recipe = _recipeService.GetRecipeById(id);

        if (recipe == null)
            return NotFound("Receita não encontrada.");

        string? userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdClaim, out int userId))
            return Unauthorized();

        if (recipe.UserId != userId)
            return Forbid();

        try
        {
            _recipeService.SubmitRecipe(id);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        return NoContent();
    }

    // PUT: api/recipes/{id}
    [Authorize]
    [HttpPut("{id}")]
    public IActionResult Update(
        int id,
        UpdateRecipeDto dto)
    {
        Recipe? recipe = _recipeService.GetRecipeById(id);

        if (recipe == null)
        {
            return NotFound(new
            {
                message = "Receita não encontrada."
            });
        }

        string? userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdClaim, out int userId))
            return Unauthorized();

        bool isAuthor = recipe.UserId == userId;
        bool isAdmin = User.IsInRole("Admin");

        if (!isAuthor && !isAdmin)
            return Forbid();

        Recipe updatedRecipe = new()
        {
            Title = dto.Title,
            Description = dto.Description,
            Instructions = dto.Instructions,
            DurationInMinutes = dto.DurationInMinutes,
            Difficulty = dto.Difficulty,
            Category = dto.Category
        };

        List<RecipeIngredient>? updatedIngredients = null;

        // Se ambas as listas forem omitidas,
        // mantemos os ingredientes atuais.
        if (dto.Ingredients != null ||
            dto.NewIngredients != null)
        {
            updatedIngredients = new List<RecipeIngredient>();

            foreach (var item in dto.Ingredients
                ?? new List<RecipeIngredientDto>())
            {
                updatedIngredients.Add(new RecipeIngredient
                {
                    IngredientId = item.IngredientId,
                    Quantity = item.Quantity,
                    Unit = item.Unit
                });
            }

            foreach (var item in dto.NewIngredients
                ?? new List<NewRecipeIngredientDto>())
            {
                updatedIngredients.Add(new RecipeIngredient
                {
                    Ingredient = new Ingredient
                    {
                        Name = item.Name.Trim(),
                        Status = IngredientStatus.Pending
                    },
                    Quantity = item.Quantity,
                    Unit = item.Unit
                });
            }
        }

        try
        {
            _recipeService.UpdateRecipe(
                id,
                updatedRecipe,
                updatedIngredients,
                isAdmin);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new
            {
                message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }

        return NoContent();
    }

    // DELETE: api/recipes/{id}
    [Authorize]
    [HttpDelete("{id}")]
    public IActionResult Delete(int id)
    {
        Recipe? recipe = _recipeService.GetRecipeById(id);

        if (recipe == null)
            return NotFound();

        string? userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdClaim, out int userId))
            return Unauthorized();

        bool isAuthor = recipe.UserId == userId;
        bool isAdmin = User.IsInRole("Admin");

        if (!isAuthor && !isAdmin)
            return Forbid();

        try
        {
            _recipeService.DeleteRecipe(id);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }

        return NoContent();
    }

    // POST: api/recipes/{id}/approve
    [Authorize(Roles = "Admin")]
    [HttpPost("{id}/approve")]
    public IActionResult Approve(int id)
    {
        try
        {
            _recipeService.ApproveRecipe(id);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        return NoContent();
    }

    // POST: api/recipes/{id}/reject
    [Authorize(Roles = "Admin")]
    [HttpPost("{id}/reject")]
    public IActionResult Reject(int id)
    {
        try
        {
            _recipeService.RejectRecipe(id);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        return NoContent();
    }
}
