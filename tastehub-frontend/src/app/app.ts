import { Component, OnInit, OnDestroy, inject, signal } from '@angular/core';

import { Router, RouterLink, RouterLinkActive, RouterOutlet, NavigationEnd } from '@angular/router';

import { HttpClient, HttpHeaders } from '@angular/common/http';

import { Subject, forkJoin, of } from 'rxjs';
import { catchError, filter, takeUntil } from 'rxjs/operators';

import { AuthService } from './services/auth';
import { ChefCursor } from './shared/chef-cursor/chef-cursor';

interface PendingRecipe {
  id: number;
  status: number;
}

interface PendingIngredient {
  id: number;
}

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ChefCursor],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App implements OnInit, OnDestroy {
  authService = inject(AuthService);

  private router = inject(Router);
  private http = inject(HttpClient);

  private readonly destroy$ = new Subject<void>();

  private readonly recipesUrl = 'http://localhost:5199/api/recipes';

  private readonly ingredientsUrl = 'http://localhost:5199/api/ingredients';

  // Número total de aprovações pendentes
  pendingApprovals = signal(0);

  // Atualiza o contador após aprovar ou rejeitar pedidos
  private readonly onApprovalsChanged = () => {
    this.loadPendingApprovals();
  };

  ngOnInit(): void {
    // Escuta alterações realizadas no dashboard
    window.addEventListener('tastehub:pending-approvals-changed', this.onApprovalsChanged);

    // Verifica os pedidos pendentes ao iniciar
    this.loadPendingApprovals();

    // Atualiza o contador quando muda de página
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntil(this.destroy$),
      )
      .subscribe(() => {
        this.loadPendingApprovals();
      });
  }

  loadPendingApprovals(): void {
    const user = this.authService.getUser();
    const token = this.authService.getToken();

    // Apenas administradores podem consultar pendentes
    if (user?.role !== 'Admin' || !token) {
      this.pendingApprovals.set(0);
      return;
    }

    const headers = new HttpHeaders({
      Authorization: `Bearer ${token}`,
    });

    // Consulta receitas e ingredientes em simultâneo
    forkJoin({
      recipes: this.http
        .get<PendingRecipe[]>(this.recipesUrl, { headers })
        .pipe(catchError(() => of(null))),

      ingredients: this.http
        .get<PendingIngredient[]>(`${this.ingredientsUrl}/pending`, { headers })
        .pipe(catchError(() => of(null))),
    })
      .pipe(takeUntil(this.destroy$))
      .subscribe(({ recipes, ingredients }) => {
        // Se ambas as consultas falharem,
        // mantém o valor anterior.
        if (recipes === null && ingredients === null) {
          return;
        }

        // Receitas com estado Pending = 1
        const pendingRecipes = recipes ? recipes.filter((recipe) => recipe.status === 1).length : 0;

        // Ingredientes devolvidos pelo endpoint /pending
        const pendingIngredients = ingredients?.length ?? 0;

        // Soma dos pedidos pendentes
        this.pendingApprovals.set(pendingRecipes + pendingIngredients);
      });
  }

  logout(): void {
    // Limpa o contador ao terminar sessão
    this.pendingApprovals.set(0);

    this.authService.logout();

    this.router.navigate(['/']);
  }

  ngOnDestroy(): void {
    // Remove o evento personalizado
    window.removeEventListener('tastehub:pending-approvals-changed', this.onApprovalsChanged);

    // Termina as subscrições
    this.destroy$.next();
    this.destroy$.complete();
  }
}
