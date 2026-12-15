import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';

import { LoginResult, User } from '../models';

const STORAGE_KEY = 'knowledgehub-session';

interface Session {
  token: string;
  expiresAt: string;
  user: User;
}

/**
 * Keeps the logged-in user and their JWT.
 * The session is saved in localStorage so a page refresh doesn't log you out.
 * (localStorage is simple for learning; real apps often prefer an HttpOnly cookie,
 * which JavaScript - and so an XSS attack - can't read.)
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly session = signal<Session | null>(this.loadSession());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly isLoggedIn = computed(() => this.session() !== null);
  readonly isAdmin = computed(() => this.user()?.role === 'Admin');

  /** The JWT for the Authorization header, or null when logged out or expired. */
  token(): string | null {
    const session = this.session();
    if (!session) {
      return null;
    }
    if (new Date(session.expiresAt).getTime() <= Date.now()) {
      this.clear();
      return null;
    }
    return session.token;
  }

  login(email: string, password: string): Observable<LoginResult> {
    return this.http.post<LoginResult>('/api/auth/login', { email, password }).pipe(
      tap((result) => {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(result));
        this.session.set(result);
      }),
    );
  }

  logout(): void {
    this.clear();
    void this.router.navigate(['/login']);
  }

  private clear(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
  }

  private loadSession(): Session | null {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      const session = saved ? (JSON.parse(saved) as Session) : null;
      return session && new Date(session.expiresAt).getTime() > Date.now() ? session : null;
    } catch {
      return null;
    }
  }
}
