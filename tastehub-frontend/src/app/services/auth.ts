
import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface LoginResponse {
  token: string;
  user: {
    id: number;
    name: string;
    email: string;
    role: string;
  };
}

export interface RegisterResponse {
  id: number;
  name: string;
  email: string;
}

@Injectable({
  providedIn: 'root',
})
export class AuthService {

  private http = inject(HttpClient);
  private apiUrl = 'http://localhost:5199/api/users';

  // Recuperar a sessão guardada ao iniciar a aplicação
  private token: string | null =
    sessionStorage.getItem('tastehub_token');

  private currentUser = signal<LoginResponse['user'] | null>(
    this.loadUser()
  );

  private loadUser(): LoginResponse['user'] | null {
    const savedUser = sessionStorage.getItem('tastehub_user');

    if (!savedUser) {
      return null;
    }

    try {
      return JSON.parse(savedUser) as LoginResponse['user'];
    } catch {
      sessionStorage.removeItem('tastehub_user');
      return null;
    }
  }

  // Login do utilizador
  login(email: string, password: string): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(
      `${this.apiUrl}/login`,
      { email, password }
    );
  }

  // Registo de um novo utilizador
  register(
    name: string,
    email: string,
    password: string
  ): Observable<RegisterResponse> {
    return this.http.post<RegisterResponse>(
      `${this.apiUrl}/register`,
      { name, email, password }
    );
  }

  // Guardar o token JWT
  setToken(token: string): void {
    this.token = token;
    sessionStorage.setItem('tastehub_token', token);
  }

  // Obter o token JWT
  getToken(): string | null {
    return this.token;
  }

  // Guardar os dados do utilizador
  setUser(user: LoginResponse['user']): void {
    this.currentUser.set(user);

    sessionStorage.setItem(
      'tastehub_user',
      JSON.stringify(user)
    );
  }

  // Obter os dados do utilizador
  getUser(): LoginResponse['user'] | null {
    return this.currentUser();
  }

  // Terminar sessão
  logout(): void {
    this.token = null;
    this.currentUser.set(null);

    sessionStorage.removeItem('tastehub_token');
    sessionStorage.removeItem('tastehub_user');
  }
}
