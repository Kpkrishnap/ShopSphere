import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, finalize, map, shareReplay, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse, AuthResponse, AuthUser } from '../models/models';

const ACCESS_KEY = 'ss_access_token';
const REFRESH_KEY = 'ss_refresh_token';
const USER_KEY = 'ss_user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly baseUrl = `${environment.apiUrl}/auth`;
  private refreshInFlight$: Observable<string> | null = null;

  readonly currentUser = signal<AuthUser | null>(this.loadStoredUser());
  readonly isAuthenticated = computed(() => {
    const user = this.currentUser();
    const access = this.accessToken;
    const refresh = this.refreshToken;
    if (!user) return false;
    if (access && !this.isJwtExpired(access)) return true;
    return !!refresh;
  });
  readonly isAdmin = computed(() => this.hasAnyRole(['SuperAdmin', 'Admin']));
  readonly isOperations = computed(() => this.hasAnyRole(['SuperAdmin', 'Admin', 'InventoryManager', 'OrderManager', 'DeliveryManager']));

  get accessToken(): string | null {
    return localStorage.getItem(ACCESS_KEY);
  }

  get refreshToken(): string | null {
    return localStorage.getItem(REFRESH_KEY);
  }

  isAccessTokenExpired(): boolean {
    const token = this.accessToken;
    return !token || this.isJwtExpired(token);
  }

  hasRole(role: string): boolean {
    return this.currentUser()?.roles.includes(role) ?? false;
  }

  hasAnyRole(roles: string[]): boolean {
    const userRoles = this.currentUser()?.roles ?? [];
    return roles.some(r => userRoles.includes(r));
  }

  register(payload: { email: string; password: string; firstName: string; lastName: string; phoneNumber?: string }): Observable<ApiResponse<AuthResponse>> {
    return this.http.post<ApiResponse<AuthResponse>>(`${this.baseUrl}/register`, payload, { withCredentials: true })
      .pipe(tap(res => this.persistSession(res.data)));
  }

  login(payload: { email: string; password: string }): Observable<ApiResponse<AuthResponse>> {
    return this.http.post<ApiResponse<AuthResponse>>(`${this.baseUrl}/login`, payload, { withCredentials: true })
      .pipe(tap(res => this.persistSession(res.data)));
  }

  /**
   * Single-flight refresh: deduplicates concurrent 401 refresh calls so rotating
   * refresh token reuse detection never gets triggered by parallel requests.
   */
  refreshAccessTokenSingleFlight(): Observable<string> {
    if (!this.refreshInFlight$) {
      this.refreshInFlight$ = this.http.post<ApiResponse<AuthResponse>>(
        `${this.baseUrl}/refresh`,
        { refreshToken: this.refreshToken },
        { withCredentials: true }
      ).pipe(
        tap(res => this.persistSession(res.data)),
        map(res => res.data.accessToken),
        shareReplay(1),
        finalize(() => { this.refreshInFlight$ = null; })
      );
    }

    return this.refreshInFlight$;
  }

  refresh(): Observable<ApiResponse<AuthResponse>> {
    return this.http.post<ApiResponse<AuthResponse>>(
      `${this.baseUrl}/refresh`,
      { refreshToken: this.refreshToken },
      { withCredentials: true }
    ).pipe(tap(res => this.persistSession(res.data)));
  }

  logout(): void {
    const rt = this.refreshToken;
    this.http.post(`${this.baseUrl}/logout`, { refreshToken: rt }, { withCredentials: true }).subscribe({
      next: () => this.clearAndRedirect(),
      error: () => this.clearAndRedirect()
    });
  }

  forgotPassword(email: string): Observable<ApiResponse<{ message: string; developmentResetToken?: string }>> {
    return this.http.post<ApiResponse<{ message: string; developmentResetToken?: string }>>(`${this.baseUrl}/forgot-password`, { email });
  }

  resetPassword(payload: { email: string; token: string; newPassword: string }): Observable<ApiResponse<unknown>> {
    return this.http.post<ApiResponse<unknown>>(`${this.baseUrl}/reset-password`, payload);
  }

  clearSession(): void {
    localStorage.removeItem(ACCESS_KEY);
    localStorage.removeItem(REFRESH_KEY);
    localStorage.removeItem(USER_KEY);
    this.currentUser.set(null);
  }

  private clearAndRedirect(): void {
    this.clearSession();
    this.router.navigate(['/auth/login']);
  }

  private persistSession(data: AuthResponse): void {
    localStorage.setItem(ACCESS_KEY, data.accessToken);
    localStorage.setItem(REFRESH_KEY, data.refreshToken);
    localStorage.setItem(USER_KEY, JSON.stringify(data.user));
    this.currentUser.set(data.user);
  }

  private isJwtExpired(token: string): boolean {
    try {
      const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
      if (typeof payload.exp !== 'number') return false;
      return Date.now() >= (payload.exp * 1000) - 15_000;
    } catch {
      return true;
    }
  }

  private loadStoredUser(): AuthUser | null {
    try {
      const raw = localStorage.getItem(USER_KEY);
      return raw ? (JSON.parse(raw) as AuthUser) : null;
    } catch {
      return null;
    }
  }
}
