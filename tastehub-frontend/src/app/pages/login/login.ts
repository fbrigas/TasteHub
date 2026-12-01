import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuthService } from '../../services/auth';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class Login {
  private authService = inject(AuthService);
  private router = inject(Router);

  email = '';
  password = '';

  errorMessage = signal('');
  isLoading = signal(false);
  showPassword = signal(false);

  togglePasswordVisibility(): void {
    this.showPassword.update((value) => !value);
  }

  onSubmit(): void {
    if (this.isLoading()) {
      return;
    }

    this.errorMessage.set('');

    const email = this.email.trim();

    if (!email || !this.password) {
      this.errorMessage.set('Preenche o email e a palavra-passe.');
      return;
    }

    this.isLoading.set(true);

    this.authService
      .login(email, this.password)
      .pipe(
        finalize(() => {
          this.isLoading.set(false);
        }),
      )
      .subscribe({
        next: (response) => {
          this.authService.setToken(response.token);
          this.authService.setUser(response.user);

          this.router.navigate(['/']);
        },

        error: (error) => {
          if (error.status === 401) {
            this.errorMessage.set('Email ou palavra-passe incorretos.');
          } else if (error.status === 0) {
            this.errorMessage.set(
              'Não foi possível contactar o servidor. Verifica se a API está em execução.',
            );
          } else {
            this.errorMessage.set('Ocorreu um erro ao iniciar sessão. Tenta novamente.');
          }
        },
      });
  }
}
