import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { map, Observable, tap } from 'rxjs';
import { API_BASE_URL } from '../constants/api.constants';
import { AppRole } from '../constants/roles';
import { ROLE_NAMES } from '../constants/roles';
import { ApiUserProfile } from '../models/api-user-profile.model';
import { AuthSession } from '../models/auth-session.model';
import { ChangePasswordRequest } from '../models/change-password-request.model';
import { CurrentUser } from '../models/current-user.model';
import { LoginRequest } from '../models/login-request.model';
import { LoginResponse } from '../models/login-response.model';
import { UpdateProfileRequest } from '../models/update-profile-request.model';
import { TranslationService } from './translation.service';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly httpClient = inject(HttpClient);
  private readonly translationService = inject(TranslationService);
  private readonly storageKey = 'stock-management.auth-session';
  private readonly sessionState = signal<AuthSession | null>(this.readStoredSession());

  readonly session = computed(() => this.sessionState());
  readonly currentUser = computed(() => this.sessionState()?.user ?? null);
  readonly displayName = computed(() => this.buildDisplayName(this.currentUser()));
  readonly avatarInitials = computed(() => this.buildAvatarInitials(this.currentUser()));
  readonly isAuthenticated = computed(() => this.hasActiveSession());
  readonly isSuperAdmin = computed(() => this.hasAnyRole([ROLE_NAMES.superAdmin]));
  readonly hasWarehouseAssignments = computed(() => {
    const currentUser = this.currentUser();

    if (!currentUser) {
      return false;
    }

    return currentUser.roles.includes(ROLE_NAMES.superAdmin) || currentUser.assignedWarehouseIds.length > 0;
  });
  readonly isWarehouseAccessBlocked = computed(() => {
    const currentUser = this.currentUser();

    if (!currentUser) {
      return false;
    }

    return !currentUser.roles.includes(ROLE_NAMES.superAdmin) && currentUser.assignedWarehouseIds.length === 0;
  });

  login(request: LoginRequest): Observable<AuthSession> {
    return this.httpClient.post<LoginResponse>(`${API_BASE_URL}/auth/login`, {
      ...request,
      email: request.email.trim()
    }).pipe(
      map((response) => this.mapSession(response)),
      tap((session) => this.setSession(session))
    );
  }

  loadCurrentUser(): Observable<CurrentUser> {
    return this.httpClient.get<ApiUserProfile>(`${API_BASE_URL}/auth/me`).pipe(
      map((response) => this.mapCurrentUser(response)),
      tap((user) => this.updateCurrentUser(user))
    );
  }

  updateProfile(request: UpdateProfileRequest): Observable<CurrentUser> {
    return this.httpClient.put<ApiUserProfile>(`${API_BASE_URL}/auth/me`, request).pipe(
      map((response) => this.mapCurrentUser(response)),
      tap((user) => this.updateCurrentUser(user))
    );
  }

  changePassword(request: ChangePasswordRequest): Observable<void> {
    return this.httpClient.post<void>(`${API_BASE_URL}/auth/change-password`, request);
  }

  forgotPassword(email: string): Observable<void> {
    return this.httpClient.post<void>(`${API_BASE_URL}/auth/forgot-password`, {
      email: email.trim()
    });
  }

  resetPassword(email: string, token: string, newPassword: string): Observable<void> {
    return this.httpClient.post<void>(`${API_BASE_URL}/auth/reset-password`, {
      email: email.trim(),
      token,
      newPassword
    });
  }

  uploadAvatar(file: File): Observable<CurrentUser> {
    const formData = new FormData();
    formData.append('file', file);

    return this.httpClient.post<ApiUserProfile>(`${API_BASE_URL}/auth/avatar`, formData).pipe(
      map((response) => this.mapCurrentUser(response)),
      tap((user) => this.updateCurrentUser(user))
    );
  }

  getAccessToken(): string | null {
    return this.hasActiveSession() ? this.sessionState()?.accessToken ?? null : null;
  }

  hasAnyRole(expectedRoles: AppRole[]): boolean {
    const currentUser = this.currentUser();

    if (!currentUser) {
      return false;
    }

    return expectedRoles.some((role) => currentUser.roles.includes(role));
  }

  clearSession(): void {
    this.sessionState.set(null);
    localStorage.removeItem(this.storageKey);
  }

  logout(): void {
    this.clearSession();
  }

  private hasActiveSession(): boolean {
    const session = this.sessionState();

    if (!session) {
      return false;
    }

    const expiresAtUtc = Date.parse(session.expiresAtUtc);

    if (Number.isNaN(expiresAtUtc) || expiresAtUtc <= Date.now()) {
      this.clearSession();
      return false;
    }

    return true;
  }

  private setSession(session: AuthSession): void {
    this.sessionState.set(session);
    localStorage.setItem(this.storageKey, JSON.stringify(session));
  }

  private readStoredSession(): AuthSession | null {
    if (typeof localStorage === 'undefined') {
      return null;
    }

    const rawValue = localStorage.getItem(this.storageKey);

    if (!rawValue) {
      return null;
    }

    try {
      const parsedSession = JSON.parse(rawValue) as AuthSession;
      return parsedSession;
    } catch {
      localStorage.removeItem(this.storageKey);
      return null;
    }
  }

  private mapSession(response: LoginResponse): AuthSession {
    return {
      accessToken: response.accessToken,
      expiresAtUtc: response.expiresAtUtc,
      user: this.mapCurrentUser(response.user)
    };
  }

  private mapCurrentUser(response: ApiUserProfile): CurrentUser {
    return {
      id: response.id,
      email: response.email,
      firstName: response.firstName,
      lastName: response.lastName,
      avatarUrl: response.avatarUrl,
      roles: response.roles as AppRole[],
      assignedWarehouseIds: response.assignedWarehouseIds ?? [],
      isActive: response.isActive
    };
  }

  private buildDisplayName(user: CurrentUser | null): string {
    if (!user) {
      return this.translationService.translate('common.values.guestUser');
    }

    const fullName = [user.firstName, user.lastName].filter(Boolean).join(' ').trim();

    return fullName || user.email;
  }

  private buildAvatarInitials(user: CurrentUser | null): string {
    if (!user) {
      return 'U';
    }

    const initials = [user.firstName, user.lastName]
      .filter((value): value is string => Boolean(value))
      .map((value) => value.trim().charAt(0).toUpperCase())
      .join('');

    return initials || user.email.trim().charAt(0).toUpperCase() || 'U';
  }

  private updateCurrentUser(user: CurrentUser): void {
    const currentSession = this.sessionState();

    if (!currentSession) {
      return;
    }

    this.setSession({
      ...currentSession,
      user
    });
  }
}
