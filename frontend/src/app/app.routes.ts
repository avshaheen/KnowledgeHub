import { Routes } from '@angular/router';

import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'chat' },
  {
    path: 'login',
    title: 'Log in · KnowledgeHub',
    loadComponent: () => import('./features/login/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'chat',
    title: 'Ask · KnowledgeHub',
    canActivate: [authGuard], // not logged in -> /login
    loadComponent: () => import('./features/chat/chat-page').then((m) => m.ChatPage),
  },
  {
    path: 'documents',
    title: 'Documents · KnowledgeHub',
    canActivate: [authGuard],
    loadComponent: () => import('./features/documents/documents-page').then((m) => m.DocumentsPage),
  },
  { path: '**', redirectTo: 'chat' },
];
