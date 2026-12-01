import { Component, OnInit, OnDestroy, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth';
import { RecipeService } from '../../services/recipe';
import { MEASUREMENT_UNITS } from '../../shared/measurement-units';

interface RecipeIngredient {
  ingredientId: number;
  quantity: number;
  unit: string;
}

interface NewRecipeIngredient {
  name: string;
  quantity: number;
  unit: string;
}

interface Ingredient {
  id: number;
  name: string;
}

interface CreatedRecipe {
  id: number;
}

@Component({
  selector: 'app-create-recipe',
  imports: [FormsModule, RouterLink],
  templateUrl: './create-recipe.html',
  styleUrl: './create-recipe.scss',
})
export class CreateRecipe implements OnInit, OnDestroy {
  private http = inject(HttpClient);
  private authService = inject(AuthService);
  private recipeService = inject(RecipeService);

  private ingredientsUrl = 'http://localhost:5199/api/ingredients';
  private recipesUrl = 'http://localhost:5199/api/recipes';

  readonly measurementUnits = MEASUREMENT_UNITS;

  title = '';
  description = '';
  instructions = '';
  durationInMinutes = 30;
  difficulty = 0;
  category = 0;

  availableIngredients: Ingredient[] = [];

  ingredients: RecipeIngredient[] = [];
  newIngredients: NewRecipeIngredient[] = [];

  newIngredientId = 0;
  newQuantity = 100;
  newUnit = 'g';

  suggestedName = '';
  suggestedQuantity = 100;
  suggestedUnit = 'g';

  selectedImage: File | null = null;
  imagePreview: string | null = null;

  errorMessage = '';
  saveMessage = signal('');
  isSaving = signal(false);

  ngOnInit(): void {
    this.loadIngredients();
  }

  ngOnDestroy(): void {
    this.clearImage();
  }

  loadIngredients(): void {
    this.http.get<Ingredient[]>(this.ingredientsUrl).subscribe({
      next: (data) => {
        this.availableIngredients = data;
      },
      error: () => {
        this.errorMessage = 'Não foi possível carregar os ingredientes.';
      },
    });
  }

  isKnownUnit(unit: string): boolean {
    return this.measurementUnits.some((item) => item.value === unit);
  }

  private isValidQuantityAndUnit(quantity: number, unit: string): boolean {
    return (
      Number.isFinite(quantity) &&
      quantity >= 0.001 &&
      quantity <= 999999 &&
      typeof unit === 'string' &&
      this.isKnownUnit(unit)
    );
  }

  private normalizeName(name: string): string {
    return name.trim().toLocaleLowerCase('pt-PT');
  }

  onImageSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];

    this.errorMessage = '';

    if (!file) {
      return;
    }

    const allowedTypes = ['image/jpeg', 'image/png', 'image/webp'];

    if (!allowedTypes.includes(file.type)) {
      this.errorMessage = 'Seleciona uma imagem JPG, PNG ou WebP.';
      input.value = '';
      return;
    }

    if (file.size > 5 * 1024 * 1024) {
      this.errorMessage = 'A fotografia não pode ultrapassar 5 MB.';
      input.value = '';
      return;
    }

    this.clearImage();

    this.selectedImage = file;
    this.imagePreview = URL.createObjectURL(file);
  }

  clearImage(): void {
    if (this.imagePreview) {
      URL.revokeObjectURL(this.imagePreview);
    }

    this.selectedImage = null;
    this.imagePreview = null;
  }

  addIngredient(): void {
    this.errorMessage = '';

    const selectedId = Number(this.newIngredientId);

    const ingredient = this.availableIngredients.find((item) => item.id === selectedId);

    if (!ingredient) {
      this.errorMessage = 'Seleciona um ingrediente válido.';
      return;
    }

    if (this.ingredients.some((item) => item.ingredientId === selectedId)) {
      this.errorMessage = 'Este ingrediente já foi adicionado à receita.';
      return;
    }

    if (!this.isValidQuantityAndUnit(this.newQuantity, this.newUnit)) {
      this.errorMessage = 'Seleciona uma unidade e indica uma quantidade válida.';
      return;
    }

    this.ingredients.push({
      ingredientId: selectedId,
      quantity: this.newQuantity,
      unit: this.newUnit,
    });

    this.newIngredientId = 0;
    this.newQuantity = 100;
    this.newUnit = 'g';
  }

  addNewIngredient(): void {
    this.errorMessage = '';

    const name = this.suggestedName.trim();

    if (name.length < 2 || name.length > 100) {
      this.errorMessage = 'O nome deve ter entre 2 e 100 caracteres.';
      return;
    }

    if (!this.isValidQuantityAndUnit(this.suggestedQuantity, this.suggestedUnit)) {
      this.errorMessage = 'Seleciona uma unidade e indica uma quantidade válida.';
      return;
    }

    const normalizedName = this.normalizeName(name);

    const alreadyExists = this.availableIngredients.some(
      (item) => this.normalizeName(item.name) === normalizedName,
    );

    const alreadySuggested = this.newIngredients.some(
      (item) => this.normalizeName(item.name) === normalizedName,
    );

    const alreadyAdded = this.ingredients.some(
      (item) => this.normalizeName(this.getIngredientName(item.ingredientId)) === normalizedName,
    );

    if (alreadyExists || alreadySuggested || alreadyAdded) {
      this.errorMessage = 'Este ingrediente já existe ou já foi adicionado.';
      return;
    }

    this.newIngredients.push({
      name,
      quantity: this.suggestedQuantity,
      unit: this.suggestedUnit,
    });

    this.suggestedName = '';
    this.suggestedQuantity = 100;
    this.suggestedUnit = 'g';
  }

  removeIngredient(index: number): void {
    this.ingredients.splice(index, 1);
  }

  removeNewIngredient(index: number): void {
    this.newIngredients.splice(index, 1);
  }

  getIngredientName(id: number): string {
    return (
      this.availableIngredients.find((item) => item.id === id)?.name ?? 'Ingrediente desconhecido'
    );
  }

  saveRecipe(): void {
    if (this.isSaving()) {
      return;
    }

    this.errorMessage = '';
    this.saveMessage.set('');

    const token = this.authService.getToken();

    if (!token) {
      this.saveMessage.set('Tens de iniciar sessão para criar uma receita.');
      return;
    }

    if (
      this.title.trim().length < 3 ||
      this.title.trim().length > 100 ||
      !this.description.trim() ||
      this.description.trim().length > 2000 ||
      !this.instructions.trim() ||
      !Number.isInteger(this.durationInMinutes) ||
      this.durationInMinutes < 1 ||
      this.durationInMinutes > 1440 ||
      ![0, 1, 2].includes(Number(this.difficulty)) ||
      ![0, 1, 2, 3, 4, 5].includes(Number(this.category))
    ) {
      this.saveMessage.set('Verifica os campos obrigatórios da receita.');
      return;
    }

    if (this.ingredients.length + this.newIngredients.length === 0) {
      this.saveMessage.set('Adiciona pelo menos um ingrediente.');
      return;
    }

    const invalidExistingIngredient = this.ingredients.some(
      (item) => !this.isValidQuantityAndUnit(item.quantity, item.unit),
    );

    const invalidNewIngredient = this.newIngredients.some(
      (item) => !this.isValidQuantityAndUnit(item.quantity, item.unit),
    );

    if (invalidExistingIngredient || invalidNewIngredient) {
      this.saveMessage.set('Verifica as quantidades e unidades dos ingredientes.');
      return;
    }

    const existingIds = this.ingredients.map((item) => item.ingredientId);

    if (new Set(existingIds).size !== existingIds.length) {
      this.saveMessage.set('Existem ingredientes repetidos na receita.');
      return;
    }

    const recipe = {
      title: this.title.trim(),
      description: this.description.trim(),
      instructions: this.instructions.trim(),
      durationInMinutes: this.durationInMinutes,
      difficulty: this.difficulty,
      category: this.category,

      ingredients: this.ingredients.map((item) => ({
        ingredientId: item.ingredientId,
        quantity: item.quantity,
        unit: item.unit,
      })),

      newIngredients: this.newIngredients.map((item) => ({
        name: item.name.trim(),
        quantity: item.quantity,
        unit: item.unit,
      })),
    };

    const headers = new HttpHeaders({
      Authorization: `Bearer ${token}`,
    });

    this.isSaving.set(true);

    this.http.post<CreatedRecipe>(this.recipesUrl, recipe, { headers }).subscribe({
      next: (createdRecipe) => {
        if (this.selectedImage) {
          this.recipeService
            .uploadRecipeImage(createdRecipe.id, this.selectedImage, token)
            .subscribe({
              next: () => {
                this.finishSaving(
                  'Receita e fotografia guardadas com sucesso! A receita ficou em rascunho.',
                );
              },
              error: (error) => {
                console.error('Erro ao carregar fotografia:', error);

                this.isSaving.set(false);

                this.saveMessage.set(
                  `A receita foi guardada como rascunho (ID ${createdRecipe.id}), ` +
                    'mas não foi possível carregar a fotografia. ' +
                    'Podes adicioná-la mais tarde na edição da receita.',
                );
              },
            });
        } else {
          this.finishSaving('Receita guardada como rascunho com sucesso!');
        }
      },
      error: (error) => {
        this.isSaving.set(false);

        this.saveMessage.set(
          typeof error.error?.message === 'string'
            ? error.error.message
            : 'Não foi possível guardar a receita.',
        );
      },
    });
  }

  private finishSaving(message: string): void {
    this.isSaving.set(false);
    this.saveMessage.set(message);

    this.ingredients = [];
    this.newIngredients = [];

    this.title = '';
    this.description = '';
    this.instructions = '';
    this.durationInMinutes = 30;
    this.difficulty = 0;
    this.category = 0;

    this.newIngredientId = 0;
    this.newQuantity = 100;
    this.newUnit = 'g';

    this.suggestedName = '';
    this.suggestedQuantity = 100;
    this.suggestedUnit = 'g';

    this.clearImage();
  }
}
