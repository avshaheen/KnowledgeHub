import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { NotificationService } from '../notifications/notification.service';
import { AuthService } from './auth.service';

/**
 * 1. Adds "Authorization: Bearer <token>" to every API request.
 * 2. If the API answers 401 (token missing, wrong or expired), logs out and goes to the login page.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const notifications = inject(NotificationService);
  const token = auth.token();

  const request = token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(request).pipe(
    catchError((error: unknown) => {
      const isLoginRequest = req.url.endsWith('/api/auth/login'); // a wrong password is not "session expired"
      if (error instanceof HttpErrorResponse && error.status === 401 && !isLoginRequest) {
        notifications.info('Please log in again.');
        auth.logout();
      }
      return throwError(() => error);
    }),
  );
};
