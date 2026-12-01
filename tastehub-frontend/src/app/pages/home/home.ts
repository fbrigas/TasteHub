import { Component, OnInit, inject, ChangeDetectorRef } from '@angular/core';

import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';

import { RecipeService } from '../../services/recipe';
import { Recipe } from '../../models/recipe';

type SortOption = 'recent' | 'title' | 'duration' | 'rating';

type SearchableRecipe = Recipe;

@Component({
  selector: 'app-home',
  templateUrl: './home.html',
  imports: [RouterLink, FormsModule],
  styleUrl: './home.scss',
})
export class Home implements OnInit {
  private cdr = inject(ChangeDetectorRef);
  private recipeService = inject(RecipeService);

  private readonly apiUrl = 'http://localhost:5199';

  recipes: SearchableRecipe[] = [];

  searchTerm = '';
  selectedCategory = '';
  maxDuration = 0;
  sortBy: SortOption = 'recent';

  isLoading = true;
  errorMessage = '';

  // Construir o endereço correto das fotografias.
  getImageUrl(imageUrl: string | null | undefined): string {
    if (!imageUrl?.trim()) {
      return '';
    }

    const url = imageUrl.trim();

    // Corrigir os caminhos antigos das receitas de demonstração.
    if (url.startsWith('/images/recipes/')) {
      const fileName = url.substring('/images/recipes/'.length);

      return `${this.apiUrl}/uploads/recipes/${fileName}`;
    }

    // Fotografias guardadas no backend.
    if (url.startsWith('/uploads/')) {
      return `${this.apiUrl}${url}`;
    }

    // Outros caminhos relativos ao backend.
    if (url.startsWith('/')) {
      return `${this.apiUrl}${url}`;
    }

    // URLs completas, como fotografias externas.
    return url;
  }

  ngOnInit(): void {
    this.recipeService.getRecipes().subscribe({
      next: (data) => {
        this.recipes = data;
        this.isLoading = false;
        this.cdr.markForCheck();
      },

      error: (error) => {
        console.error('Erro ao obter receitas:', error);

        this.errorMessage = 'Não foi possível carregar as receitas.';

        this.isLoading = false;
        this.cdr.markForCheck();
      },
    });
  }

  // Categorias existentes nas receitas.
  get categories(): string[] {
    return [...new Set(this.recipes.map((recipe) => String(recipe.category)))].sort(
      (a, b) => Number(a) - Number(b),
    );
  }

  // Receitas após aplicar pesquisa, filtros e ordenação.
  get filteredRecipes(): SearchableRecipe[] {
    const search = this.searchTerm.trim().toLocaleLowerCase('pt-PT');

    const filtered = this.recipes.filter((recipe) => {
      const titleMatches = recipe.title.toLocaleLowerCase('pt-PT').includes(search);

      const ingredientMatches =
        recipe.ingredients?.some((ingredient) =>
          ingredient.name.toLocaleLowerCase('pt-PT').includes(search),
        ) ?? false;

      const matchesSearch = !search || titleMatches || ingredientMatches;

      const matchesCategory =
        this.selectedCategory === '' || String(recipe.category) === this.selectedCategory;

      const matchesDuration =
        this.maxDuration === 0 || recipe.durationInMinutes <= this.maxDuration;

      return matchesSearch && matchesCategory && matchesDuration;
    });

    switch (this.sortBy) {
      case 'title':
        return filtered.sort((a, b) => a.title.localeCompare(b.title, 'pt-PT'));

      case 'duration':
        return filtered.sort((a, b) => a.durationInMinutes - b.durationInMinutes);

      case 'rating':
        return filtered.sort((a, b) => (b.averageRating ?? 0) - (a.averageRating ?? 0));

      default:
        return filtered.sort((a, b) => b.id - a.id);
    }
  }

  // Nome apresentado para cada categoria.
  getCategoryName(category: Recipe['category'] | string): string {
    const names: Record<string, string> = {
      '0': 'Entrada',
      '1': 'Prato principal',
      '2': 'Sobremesa',
      '3': 'Sopa',
      '4': 'Bebida',
      '5': 'Lanche',
    };

    return names[String(category)] ?? `Categoria ${category}`;
  }

  // Limpar pesquisa e filtros.
  clearFilters(): void {
    this.searchTerm = '';
    this.selectedCategory = '';
    this.maxDuration = 0;
    this.sortBy = 'recent';
  }
}
