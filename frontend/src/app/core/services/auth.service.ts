import { PLATFORM_ID, Service, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LoginRequest, LoginResponse, UserRole } from '../models/auth.models';

@Service()
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  login(body: LoginRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${environment.apiUrl}/auth/login`, body)
      .pipe(tap((res) => this.saveSession(res))); // tap allows us to save the token.
  }
register(body: { fullName: string; email: string;
   phoneNumber: string; password: string;
    confirmPassword: string }): Observable<void> {
    return this.http.post<void>(`${environment.apiUrl}/auth/register`, body);
  }
    forgotPassword(email: string): Observable<void> {
    return this.http.post<void>(`${environment.apiUrl}/auth/forgot-password`, { email });
  }

  resetPassword(token: string, newPassword: string, confirmPassword: string): Observable<void> {
    return this.http.post<void>(`${environment.apiUrl}/auth/reset-password`, { token, newPassword, confirmPassword });
  }
  // the token info is part of every http request.
  getToken(): string | null {
    if (!this.isBrowser) return null;

    const expiresAt = localStorage.getItem('expiresAt');
    if (expiresAt && new Date(expiresAt) <= new Date()) {
      this.logout();
    }
    return localStorage.getItem('token');
  }
  getRole(): UserRole | null {
    if (!this.isBrowser) return null;
    return localStorage.getItem('role') as UserRole | null;
  }
  logout(): void {
    if (!this.isBrowser) return;
    localStorage.removeItem('token');
    localStorage.removeItem('expiresAt');
    localStorage.removeItem('role');
  }
  private saveSession(res: LoginResponse): void {
    if (!this.isBrowser) return;
    localStorage.setItem('token', res.token);
    localStorage.setItem('expiresAt', res.expiresAt);
    localStorage.setItem('role', res.role);
  }
}
