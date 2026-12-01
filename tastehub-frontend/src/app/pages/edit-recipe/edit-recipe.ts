import { Component, OnInit, OnDestroy, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../services/auth';
import { RecipeService } from '../../services/recipe';
import { MEASUREMENT_UNITS } from '../../shared/measurement-units';

interface RecipeIngredient {
  ingredientId: number;
  name: string;
  quantity: number;
  unit: string;
}

interface EditableIngredient {
  ingredientId: number;
  name: string;
  quantity: number;
  unit: string;
}

interface NewRecipeIngredient {
  name: string;
  quantity: number;
  unit: string;
}

interface AvailableIngredient {
  id: number;
  name: string;
}

interface EditableRecipe {
  id: number;
  userId: number;
  title: string;
  description: string;
  instructions: string;
  durationInMinutes: number;
  difficulty: number;
  category: number;
  status: number;
  imageUrl?: string | null;
  ingredients: RecipeIngredient[];
}

@Component({
  selector: 'app-edit-recipe',
  imports: [FormsModule],
  templateUrl: './edit-recipe.html',
  styleUrl: './edit-recipe.scss',
})
export class EditRecipe implements OnInit, OnDestroy {
  private http = inject(HttpClient);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private authService = inject(AuthService);
  private recipeService = inject(RecipeService);

  readonly measurementUnits = MEASUREMENT_UNITS;

  private apiUrl = 'http://localhost:5199/api/recipes';
  private ingredientsUrl = 'http://localhost:5199/api/ingredients';

  recipeId = 0;
  recipeStatus = 0;

  title = '';
  description = '';
  instructions = '';
  durationInMinutes = 30;
  difficulty = 0;
  category = 0;

  availableIngredients: AvailableIngredient[] = [];
  ingredients: EditableIngredient[] = [];
  newIngredients: NewRecipeIngredient[] = [];

  selectedIngredientId = 0;
  selectedQuantity = 100;
  selectedUnit = 'g';

  suggestedName = '';
  suggestedQuantity = 100;
  suggestedUnit = 'g';

  currentImageUrl: string | null = null;
  selectedImage: File | null = null;
  imagePreview: string | null = null;

  isLoading = signal(true);
  isSaving = signal(false);
  loadError = signal('');
  saveError = signal('');
  successMessage = signal('');

  get isAdmin(): boolean {
    return this.authService.getUser()?.role === 'Admin';
  }

  private getReturnUrl(): string {
    return this.isAdmin ? '/admin' : '/my-recipes';
  }

  isKnownUnit(unit: string): boolean {
    return this.measurementUnits.some((item) => item.value === unit);
  }

  ngOnInit(): void {
    this.recipeId = Number(this.route.snapshot.paramMap.get('id'));

    if (!Number.isInteger(this.recipeId) || this.recipeId <= 0) {
      this.loadError.set('Identificador de receita inválido.');
      this.isLoading.set(false);
      return;
    }

    this.loadIngredients();
    this.loadRecipe();
  }

  ngOnDestroy(): void {
    this.clearImage();
  }

  private getHeaders(): HttpHeaders | null {
    const token = this.authService.getToken();

    if (!token) {
      return null;
    }

    return new HttpHeaders({
      Authorization: `Bearer ${token}`,
    });
  }

  getImageUrl(imageUrl: string): string {
    if (/^https?:\/\//i.test(imageUrl)) {
      return imageUrl;
    }

    if (imageUrl.startsWith('/uploads/')) {
      return `http://localhost:5199${imageUrl}`;
    }

    if (imageUrl.startsWith('uploads/')) {
      return `http://localhost:5199/${imageUrl}`;
    }

    if (imageUrl.startsWith('/images/recipes/')) {
      const fileName = imageUrl.split('/').pop();
      return `http://localhost:5199/uploads/recipes/${fileName}`;
    }

    if (imageUrl.startsWith('images/recipes/')) {
      const fileName = imageUrl.split('/').pop();
      return `http://localhost:5199/uploads/recipes/${fileName}`;
    }

    return imageUrl;
  }

  loadIngredients(): void {
    this.http.get<AvailableIngredient[]>(this.ingredientsUrl).subscribe({
      next: (data) => {
        this.availableIngredients = data;
      },
      error: () => {
        this.saveError.set('Não foi possível carregar a lista de ingredientes.');
      },
    });
  }

  loadRecipe(): void {
    const headers = this.getHeaders();

    if (!headers) {
      this.loadError.set('Tens de iniciar sessão.');
      this.isLoading.set(false);
      return;
    }

    this.isLoading.set(true);
    this.loadError.set('');

    this.http.get<EditableRecipe>(`${this.apiUrl}/${this.recipeId}`, { headers }).subscribe({
      next: (recipe) => {
        const user = this.authService.getUser();
        const isAuthor = user?.id === recipe.userId;

        if (!this.isAdmin && !isAuthor) {
          this.loadError.set('Não tens permissão para editar esta receita.');
          this.isLoading.set(false);
          return;
        }

        if (!this.isAdmin && recipe.status !== 0 && recipe.status !== 3) {
          this.loadError.set('Apenas receitas em rascunho ou rejeitadas podem ser editadas.');
          this.isLoading.set(false);
          return;
        }

        this.recipeStatus = recipe.status;
        this.title = recipe.title;
        this.description = recipe.description;
        this.instructions = recipe.instructions;
        this.durationInMinutes = recipe.durationInMinutes;
        this.difficulty = recipe.difficulty;
        this.category = recipe.category;
        this.currentImageUrl = recipe.imageUrl ?? null;

        this.ingredients = (recipe.ingredients ?? []).map((item) => ({
          ingredientId: item.ingredientId,
          name: item.name,
          quantity: item.quantity,
          unit: item.unit,
        }));

        this.isLoading.set(false);
      },
      error: (error) => {
        if (error.status === 401) {
          this.loadError.set('A tua sessão expirou.');
        } else if (error.status === 403) {
          this.loadError.set('Não tens permissão para editar esta receita.');
        } else if (error.status === 404) {
          this.loadError.set('Receita não encontrada ou sem permissão de acesso.');
        } else {
          this.loadError.set('Não foi possível carregar a receita.');
        }

        this.isLoading.set(false);
      },
    });
  }

  addIngredient(): void {
    this.saveError.set('');

    const ingredient = this.availableIngredients.find(
      (item) => item.id === Number(this.selectedIngredientId),
    );

    if (!ingredient) {
      this.saveError.set('Seleciona um ingrediente.');
      return;
    }

    if (this.ingredients.some((item) => item.ingredientId === ingredient.id)) {
      this.saveError.set('Este ingrediente já está na receita.');
      return;
    }

    if (!this.isValidQuantityAndUnit(this.selectedQuantity, this.selectedUnit)) {
      this.saveError.set('Indica uma quantidade e uma unidade válidas.');
      return;
    }

    this.ingredients.push({
      ingredientId: ingredient.id,
      name: ingredient.name,
      quantity: this.selectedQuantity,
      unit: this.selectedUnit.trim(),
    });

    this.selectedIngredientId = 0;
    this.selectedQuantity = 100;
    this.selectedUnit = 'g';
  }

  removeIngredient(index: number): void {
    this.ingredients.splice(index, 1);
  }

  addNewIngredient(): void {
    this.saveError.set('');

    if (this.isAdmin && this.recipeStatus === 2) {
      this.saveError.set(
        'Não podes adicionar ingredientes novos pendentes a uma receita aprovada.',
      );
      return;
    }

    const name = this.suggestedName.trim();

    if (name.length < 2 || name.length > 100) {
      this.saveError.set('O nome do ingrediente deve ter entre 2 e 100 caracteres.');
      return;
    }

    if (!this.isValidQuantityAndUnit(this.suggestedQuantity, this.suggestedUnit)) {
      this.saveError.set('Indica uma quantidade e uma unidade válidas.');
      return;
    }

    const normalizedName = name.toLocaleLowerCase();

    if (
      this.newIngredients.some((item) => item.name.toLocaleLowerCase() === normalizedName) ||
      this.ingredients.some((item) => item.name.toLocaleLowerCase() === normalizedName) ||
      this.availableIngredients.some((item) => item.name.toLocaleLowerCase() === normalizedName)
    ) {
      this.saveError.set('Este ingrediente já existe ou já foi adicionado.');
      return;
    }

    this.newIngredients.push({
      name,
      quantity: this.suggestedQuantity,
      unit: this.suggestedUnit.trim(),
    });

    this.suggestedName = '';
    this.suggestedQuantity = 100;
    this.suggestedUnit = 'g';
  }

  removeNewIngredient(index: number): void {
    this.newIngredients.splice(index, 1);
  }

  private isValidQuantityAndUnit(quantity: number, unit: string): boolean {
    return (
      Number.isFinite(quantity) &&
      quantity >= 0.001 &&
      quantity <= 999999 &&
      !!unit?.trim() &&
      unit.trim().length <= 20
    );
  }

  onImageSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];

    this.saveError.set('');

    if (!file) {
      return;
    }

    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) {
      this.saveError.set('Seleciona uma fotografia JPG, PNG ou WebP.');
      input.value = '';
      return;
    }

    if (file.size > 5 * 1024 * 1024) {
      this.saveError.set('A fotografia não pode ultrapassar 5 MB.');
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

  saveRecipe(): void {
    if (this.isSaving() || this.isLoading() || this.loadError()) {
      return;
    }

    this.saveError.set('');
    this.successMessage.set('');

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
      this.saveError.set('Verifica os campos obrigatórios da receita.');
      return;
    }

    if (this.ingredients.length + this.newIngredients.length === 0) {
      this.saveError.set('A receita precisa de pelo menos um ingrediente.');
      return;
    }

    if (
      this.ingredients.some((item) => !this.isValidQuantityAndUnit(item.quantity, item.unit)) ||
      this.newIngredients.some((item) => !this.isValidQuantityAndUnit(item.quantity, item.unit))
    ) {
      this.saveError.set('Verifica as quantidades e unidades dos ingredientes.');
      return;
    }

    if (this.recipeStatus === 2 && this.newIngredients.length > 0) {
      this.saveError.set('Uma receita aprovada não pode receber ingredientes novos pendentes.');
      return;
    }

    const headers = this.getHeaders();
    const token = this.authService.getToken();

    if (!headers || !token) {
      this.saveError.set('Tens de iniciar sessão.');
      return;
    }

    const updatedRecipe = {
      title: this.title.trim(),
      description: this.description.trim(),
      instructions: this.instructions.trim(),
      durationInMinutes: this.durationInMinutes,
      difficulty: this.difficulty,
      category: this.category,

      ingredients: this.ingredients.map((item) => ({
        ingredientId: item.ingredientId,
        quantity: item.quantity,
        unit: item.unit.trim(),
      })),

      newIngredients: this.newIngredients.map((item) => ({
        name: item.name.trim(),
        quantity: item.quantity,
        unit: item.unit.trim(),
      })),
    };

    this.isSaving.set(true);

    this.http.put<void>(`${this.apiUrl}/${this.recipeId}`, updatedRecipe, { headers }).subscribe({
      next: () => {
        if (this.selectedImage) {
          this.uploadImage(token);
        } else {
          this.finishSaving();
        }
      },
      error: (error) => {
        this.isSaving.set(false);

        this.saveError.set(
          typeof error.error?.message === 'string'
            ? error.error.message
            : 'Não foi possível atualizar a receita.',
        );
      },
    });
  }

  private uploadImage(token: string): void {
    if (!this.selectedImage) {
      this.finishSaving();
      return;
    }

    this.recipeService.uploadRecipeImage(this.recipeId, this.selectedImage, token).subscribe({
      next: () => {
        this.finishSaving();
      },
      error: (error) => {
        console.error('Erro ao atualizar fotografia:', error);

        this.isSaving.set(false);
        this.saveError.set(
          'Os dados foram atualizados, mas não foi possível carregar a fotografia.',
        );
      },
    });
  }

  private finishSaving(): void {
    this.isSaving.set(false);
    this.successMessage.set('Receita atualizada com sucesso!');
    this.clearImage();
    this.router.navigate([this.getReturnUrl()]);
  }

  cancel(): void {
    this.router.navigate([this.getReturnUrl()]);
  }
}
