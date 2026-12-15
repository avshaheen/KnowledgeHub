import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';
import { describeHttpError } from '../../core/http/problem';

/** Log in. The demo users are listed so you can switch quickly and see how permissions change the answers. */
@Component({
  selector: 'app-login-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <form class="card login" (submit)="$event.preventDefault(); login()">
        <h2>Log in to KnowledgeHub</h2>
        <p class="muted">Ask questions about Northstar Tech's company documents.</p>

        <label for="email">Email</label>
        <input id="email" type="email" autocomplete="username" [value]="email()" (input)="email.set($any($event.target).value)" />

        <label for="password">Password</label>
        <input id="password" type="password" autocomplete="current-password" [value]="password()" (input)="password.set($any($event.target).value)" />

        @if (error()) {
          <p class="error">{{ error() }}</p>
        }

        <button type="submit" class="btn btn-primary" [disabled]="loading() || !email() || !password()">
          @if (loading()) {
            <span class="spinner"></span>
          } @else {
            Log in
          }
        </button>
      </form>

      <div class="card demo">
        <h3>Demo users</h3>
        <p class="muted small">All passwords: <code>Password123!</code>. Each one sees different documents.</p>
        @for (demo of demoUsers; track demo.email) {
          <button type="button" class="demo-user" (click)="useDemo(demo.email)">
            <strong>{{ demo.name }}</strong>
            <span class="muted">{{ demo.label }}</span>
          </button>
        }
      </div>
    </div>
  `,
  styles: `
    .page {
      height: 100%;
      overflow-y: auto;
      display: flex;
      flex-wrap: wrap;
      justify-content: center;
      align-items: center;
      gap: 1.25rem;
      padding: 1.5rem;
    }
    .card {
      padding: 1.5rem;
      width: min(380px, 100%);
    }
    .login {
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
    }
    h2,
    h3 {
      margin: 0;
    }
    p {
      margin: 0 0 0.5rem;
    }
    label {
      font-weight: 600;
      font-size: 0.88rem;
      margin-top: 0.4rem;
    }
    input {
      font: inherit;
      padding: 0.6rem 0.75rem;
      border: 1px solid var(--border);
      border-radius: var(--radius-sm);
    }
    button[type='submit'] {
      margin-top: 0.8rem;
    }
    .error {
      color: var(--danger);
      font-size: 0.9rem;
      margin: 0.3rem 0 0;
    }
    .small {
      font-size: 0.85rem;
      margin-top: 0.3rem;
    }
    .demo-user {
      display: flex;
      flex-direction: column;
      width: 100%;
      margin-top: 0.4rem;
      padding: 0.6rem 0.75rem;
      border: 1px solid var(--border);
      border-radius: var(--radius-sm);
      background: var(--surface);
      text-align: left;
      font: inherit;
      cursor: pointer;
    }
    .demo-user:hover {
      border-color: var(--primary);
    }
    .demo-user .muted {
      font-size: 0.82rem;
    }
  `,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly email = signal('');
  protected readonly password = signal('');
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly demoUsers = [
    { email: 'admin@northstar.local', name: 'Layla Haddad', label: 'Admin · sees all documents, can upload' },
    { email: 'sara@northstar.local', name: 'Sara Khan', label: 'HR · sees Everyone + HR documents' },
    { email: 'omar@northstar.local', name: 'Omar Farouk', label: 'Engineering · sees Everyone + Engineering' },
    { email: 'maya@northstar.local', name: 'Maya Fernandes', label: 'Sales · sees Everyone + Sales' },
  ];

  constructor() {
    if (this.auth.isLoggedIn()) {
      void this.router.navigate(['/chat']);
    }
  }

  protected useDemo(email: string): void {
    this.email.set(email);
    this.password.set('Password123!');
    this.login();
  }

  protected login(): void {
    this.loading.set(true);
    this.error.set(null);
    this.auth.login(this.email().trim(), this.password()).subscribe({
      next: () => void this.router.navigate(['/chat']),
      error: (error: unknown) => {
        this.error.set(describeHttpError(error));
        this.loading.set(false);
      },
    });
  }
}
