import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, map, of, switchMap, tap } from 'rxjs';
import { tokenStorage } from '../../api/token-storage';

export interface User {
  id: string;
  name: string;
  email: string;
}

export interface Credentials {
  email: string;
  password: string;
}

export interface Registration extends Credentials {
  name: string;
}

interface Session {
  accessToken: string;
  expiresAt: string;
  user: User;
}

@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly _user = signal<User | null>(null);
  private readonly _sessionExpired = signal(false);

  readonly user = this._user.asReadonly();
  readonly isAuthenticated = computed(() => this._user() !== null);
  readonly sessionExpired = this._sessionExpired.asReadonly();

  restoreSession(): Observable<User | null> {
    if (!tokenStorage.get()) return of(null);

    return this.http.get<User>('/api/auth/me').pipe(
      tap((user) => this._user.set(user)),
      // Whatever the failure, the app starts logged out: logging in again is always possible.
      catchError(() => {
        this.clearSession();
        return of(null);
      }),
    );
  }

  login(credentials: Credentials): Observable<User> {
    return this.http.post<Session>('/api/auth/login', credentials).pipe(
      tap((session) => {
        tokenStorage.set(session.accessToken);
        this._user.set(session.user);
        this._sessionExpired.set(false);
      }),
      map((session) => session.user),
    );
  }

  registerAndLogIn(registration: Registration): Observable<User> {
    return this.http
      .post<User>('/api/auth/register', registration)
      .pipe(
        switchMap(() => this.login({ email: registration.email, password: registration.password })),
      );
  }

  logout(): void {
    this.clearSession();
    void this.router.navigateByUrl('/login');
  }

  expireSession(): void {
    this._sessionExpired.set(true);
    this.logout();
  }

  private clearSession(): void {
    tokenStorage.clear();
    this._user.set(null);
  }
}
