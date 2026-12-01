import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../services/auth';

@Component({
  selector: 'app-register',
  imports: [FormsModule, RouterLink],
  templateUrl: './register.html',
  styleUrl: './register.scss',
})
export class Register {
  private authService = inject(AuthService);
  private router = inject(Router);

  name = '';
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

    const name = this.name.trim();
    const email = this.email.trim();

    if (!name || !email || !this.password) {
      this.errorMessage.set('Preenche todos os campos.');
      return;
    }

    if (this.password.length < 6) {
      this.errorMessage.set('A palavra-passe deve ter pelo menos 6 caracteres.');
      return;
    }

    this.isLoading.set(true);

    this.authService
      .register(name, email, this.password)
      .pipe(
        finalize(() => {
          this.isLoading.set(false);
        }),
      )
      .subscribe({
        next: () => {
          this.router.navigate(['/login']);
        },

        error: (error) => {
          if (error.status === 409) {
            this.errorMessage.set('Este email já está registado.');
          } else if (error.status === 0) {
            this.errorMessage.set(
              'Não foi possível contactar o servidor. Verifica se a API está em execução.',
            );
          } else {
            this.errorMessage.set('Ocorreu um erro ao criar a conta. Tenta novamente.');
          }
        },
      });
  }
}
