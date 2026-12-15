import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

import { AuthService } from './core/auth/auth.service';
import { ToastHost } from './core/notifications/toast-host';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ToastHost],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="shell">
      <header class="topbar">
        <a class="brand" routerLink="/chat">
          <img src="favicon.svg" alt="" width="22" height="22" />
          <span>KnowledgeHub</span>
        </a>
        @if (auth.user(); as user) {
          <nav class="nav">
            <a routerLink="/chat" routerLinkActive="active">Ask</a>
            <a routerLink="/documents" routerLinkActive="active">Documents</a>
          </nav>
          <div class="user">
            <span class="user-name">{{ user.fullName }}</span>
            <span class="badge">{{ user.department }}</span>
            @if (auth.isAdmin()) {
              <span class="badge badge-processing">Admin</span>
            }
            <button type="button" class="btn btn-sm" (click)="auth.logout()">Log out</button>
          </div>
        }
      </header>
      <main class="content">
        <router-outlet />
      </main>
    </div>
    <app-toast-host />
  `,
  styles: `
    .shell {
      height: 100dvh;
      display: grid;
      grid-template-rows: auto 1fr;
    }
    .topbar {
      display: flex;
      align-items: center;
      gap: 2rem;
      padding: 0 1.25rem;
      height: 56px;
      background: var(--surface);
      border-bottom: 1px solid var(--border);
    }
    .brand {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      font-weight: 700;
      color: var(--text);
      text-decoration: none;
    }
    .nav {
      display: flex;
      gap: 0.25rem;
    }
    .nav a {
      padding: 0.4rem 0.8rem;
      border-radius: var(--radius-sm);
      color: var(--text-muted);
      text-decoration: none;
      font-weight: 500;
    }
    .nav a:hover {
      background: var(--surface-muted);
      color: var(--text);
    }
    .nav a.active {
      background: var(--primary-soft);
      color: var(--primary);
    }
    .user {
      margin-left: auto;
      display: flex;
      align-items: center;
      gap: 0.5rem;
      font-size: 0.9rem;
    }
    .user-name {
      font-weight: 600;
    }
    .content {
      min-height: 0;
      overflow: hidden;
    }
  `,
})
export class App {
  protected readonly auth = inject(AuthService);
}
