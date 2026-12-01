import { Component, OnInit, inject, signal } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../services/auth';
import { Recipe } from '../../models/recipe';

interface RecipeComment {
  id: number;
  recipeId: number;
  userId: number;
  userName: string;
  content: string;
  createdAt: string;
}

interface RatingSummary {
  average: number;
  count: number;
  myRating: number | null;
}

@Component({
  selector: 'app-recipe-detail',
  imports: [RouterLink, FormsModule],
  templateUrl: './recipe-detail.html',
  styleUrl: './recipe-detail.scss',
})
export class RecipeDetail implements OnInit {
  private route = inject(ActivatedRoute);
  private http = inject(HttpClient);
  private authService = inject(AuthService);

  private recipesUrl = 'http://localhost:5199/api/recipes';
  private favoritesUrl = 'http://localhost:5199/api/favorites';
  private commentsUrl = 'http://localhost:5199/api/comments';
  private ratingsUrl = 'http://localhost:5199/api/ratings';

  getImageUrl(imageUrl: string | null | undefined): string {
    if (!imageUrl) {
      return '';
    }

    const apiUrl = 'http://localhost:5199';
    const imagePath = imageUrl.trim();

    // Imagens que já têm um endereço completo
    if (imagePath.startsWith('http://') || imagePath.startsWith('https://')) {
      return imagePath;
    }

    // Imagens antigas das receitas iniciais
    if (imagePath.startsWith('/images/recipes/')) {
      const fileName = imagePath.split('/').pop();

      return `${apiUrl}/uploads/recipes/${fileName}`;
    }

    // Imagens guardadas diretamente na pasta uploads
    if (imagePath.startsWith('/uploads/')) {
      return `${apiUrl}${imagePath}`;
    }

    // Caminhos relativos sem barra inicial
    if (imagePath.startsWith('uploads/')) {
      return `${apiUrl}/${imagePath}`;
    }

    if (imagePath.startsWith('images/recipes/')) {
      const fileName = imagePath.split('/').pop();

      return `${apiUrl}/uploads/recipes/${fileName}`;
    }

    return imagePath;
  }

  recipe = signal<Recipe | null>(null);
  isLoading = signal(true);
  errorMessage = signal('');

  // Favoritos
  isFavorite = signal(false);
  isLoadingFavorite = signal(false);
  isSavingFavorite = signal(false);
  favoriteMessage = signal('');

  // Comentários
  comments = signal<RecipeComment[]>([]);
  newComment = '';
  isSavingComment = signal(false);
  commentMessage = signal('');
  deletingCommentIds = signal<number[]>([]);

  // Avaliações
  rating = signal<RatingSummary>({
    average: 0,
    count: 0,
    myRating: null,
  });
  selectedRating = 0;
  isSavingRating = signal(false);
  ratingMessage = signal('');

  backUrl = '/';
  backText = '← Voltar às receitas';

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    const origin = this.route.snapshot.queryParamMap.get('from');

    if (origin === 'admin') {
      this.backUrl = '/admin';
      this.backText = '← Voltar às receitas em aprovação';
    } else if (origin === 'my-recipes') {
      this.backUrl = '/my-recipes';
      this.backText = '← Voltar às minhas receitas';
    } else if (origin === 'favorites') {
      this.backUrl = '/favorites';
      this.backText = '← Voltar aos meus favoritos';
    }

    if (!Number.isInteger(id) || id <= 0) {
      this.errorMessage.set('Identificador de receita inválido.');
      this.isLoading.set(false);
      return;
    }

    this.loadRecipe(id);
  }

  private getHeaders(): HttpHeaders | null {
    const token = this.authService.getToken();

    return token ? new HttpHeaders({ Authorization: `Bearer ${token}` }) : null;
  }

  isLoggedIn(): boolean {
    return !!this.authService.getToken();
  }

  canDeleteComment(comment: RecipeComment): boolean {
    const user = this.authService.getUser();

    return !!user && (user.id === comment.userId || user.role === 'Admin');
  }

  loadRecipe(id: number): void {
    const headers = this.getHeaders() ?? new HttpHeaders();

    this.http.get<Recipe>(`${this.recipesUrl}/${id}`, { headers }).subscribe({
      next: (data) => {
        this.recipe.set(data);
        this.isLoading.set(false);

        // Comentários e avaliações apenas em receitas aprovadas
        if (data.status === 2) {
          this.loadComments(id);
          this.loadRatings(id);

          if (this.isLoggedIn()) {
            this.checkFavorite(id);
          }
        }
      },
      error: (error) => {
        this.isLoading.set(false);

        if (error.status === 401) {
          this.errorMessage.set('A tua sessão expirou.');
        } else if (error.status === 403) {
          this.errorMessage.set('Não tens permissão para consultar esta receita.');
        } else if (error.status === 404) {
          this.errorMessage.set('Receita não encontrada ou sem permissão de acesso.');
        } else {
          this.errorMessage.set('Não foi possível carregar a receita.');
        }
      },
    });
  }

  // FAVORITOS

  checkFavorite(recipeId: number): void {
    const headers = this.getHeaders();
    if (!headers) return;

    this.isLoadingFavorite.set(true);

    this.http
      .get<{ isFavorite: boolean }>(`${this.favoritesUrl}/${recipeId}`, { headers })
      .subscribe({
        next: (response) => {
          this.isFavorite.set(response.isFavorite);
          this.isLoadingFavorite.set(false);
        },
        error: () => {
          this.isLoadingFavorite.set(false);
          this.favoriteMessage.set('Não foi possível consultar os favoritos.');
        },
      });
  }

  toggleFavorite(recipeId: number): void {
    const headers = this.getHeaders();

    if (!headers || this.isSavingFavorite() || this.isLoadingFavorite()) {
      return;
    }

    this.isSavingFavorite.set(true);
    this.favoriteMessage.set('');

    const request = this.isFavorite()
      ? this.http.delete<void>(`${this.favoritesUrl}/${recipeId}`, { headers })
      : this.http.post<void>(`${this.favoritesUrl}/${recipeId}`, {}, { headers });

    request.subscribe({
      next: () => {
        const newValue = !this.isFavorite();
        this.isFavorite.set(newValue);
        this.isSavingFavorite.set(false);
        this.favoriteMessage.set(
          newValue ? 'Receita adicionada aos favoritos!' : 'Receita removida dos favoritos.',
        );
      },
      error: () => {
        this.isSavingFavorite.set(false);
        this.favoriteMessage.set('Não foi possível atualizar os favoritos.');
      },
    });
  }

  // COMENTÁRIOS

  loadComments(recipeId: number): void {
    this.http.get<RecipeComment[]>(`${this.commentsUrl}/recipe/${recipeId}`).subscribe({
      next: (data) => this.comments.set(data),
      error: () => this.commentMessage.set('Erro ao carregar comentários.'),
    });
  }

  addComment(recipeId: number): void {
    const headers = this.getHeaders();
    const content = this.newComment.trim();

    if (!headers || this.isSavingComment()) return;

    if (!content || content.length > 1000) {
      this.commentMessage.set('Escreve um comentário com até 1000 caracteres.');
      return;
    }

    this.isSavingComment.set(true);
    this.commentMessage.set('');

    this.http.post(`${this.commentsUrl}/recipe/${recipeId}`, { content }, { headers }).subscribe({
      next: () => {
        this.newComment = '';
        this.isSavingComment.set(false);
        this.commentMessage.set('Comentário publicado!');
        this.loadComments(recipeId);
      },
      error: () => {
        this.isSavingComment.set(false);
        this.commentMessage.set('Não foi possível publicar o comentário.');
      },
    });
  }

  deleteComment(commentId: number, recipeId: number): void {
    const headers = this.getHeaders();

    if (!headers || this.deletingCommentIds().includes(commentId)) {
      return;
    }

    this.deletingCommentIds.update((ids) => [...ids, commentId]);
    this.commentMessage.set('');

    this.http.delete<void>(`${this.commentsUrl}/${commentId}`, { headers }).subscribe({
      next: () => {
        this.deletingCommentIds.update((ids) => ids.filter((id) => id !== commentId));
        this.loadComments(recipeId);
      },
      error: () => {
        this.deletingCommentIds.update((ids) => ids.filter((id) => id !== commentId));
        this.commentMessage.set('Não foi possível eliminar o comentário.');
      },
    });
  }

  // AVALIAÇÕES

  loadRatings(recipeId: number): void {
    const headers = this.getHeaders() ?? new HttpHeaders();

    this.http.get<RatingSummary>(`${this.ratingsUrl}/recipe/${recipeId}`, { headers }).subscribe({
      next: (data) => {
        this.rating.set(data);

        if (data.myRating !== null) {
          this.selectedRating = data.myRating;
        }
      },
      error: () => {
        this.ratingMessage.set('Não foi possível carregar as avaliações.');
      },
    });
  }

  saveRating(recipeId: number): void {
    const headers = this.getHeaders();

    if (!headers || this.isSavingRating()) return;

    this.isSavingRating.set(true);
    this.ratingMessage.set('');

    this.http
      .post(
        `${this.ratingsUrl}/recipe/${recipeId}`,
        { value: Number(this.selectedRating) },
        { headers },
      )
      .subscribe({
        next: () => {
          this.isSavingRating.set(false);
          this.ratingMessage.set('Avaliação guardada!');
          this.loadRatings(recipeId);
        },
        error: () => {
          this.isSavingRating.set(false);
          this.ratingMessage.set('Não foi possível guardar a avaliação.');
        },
      });
  }
  // Avaliar ao clicar nas estrelas
  rateRecipe(recipeId: number, stars: number): void {
    if (this.isSavingRating()) return;

    this.selectedRating = stars;
    this.saveRating(recipeId);
  }
}
