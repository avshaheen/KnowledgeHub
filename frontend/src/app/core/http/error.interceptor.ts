import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { NotificationService } from '../notifications/notification.service';
import { describeHttpError } from './problem';

/** Shows a toast for every failed API call, then rethrows so callers can still react. */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const notifications = inject(NotificationService);

  return next(req).pipe(
    catchError((error: unknown) => {
      // 401 is handled by authInterceptor (log out) and by the login page (wrong password).
      if (error instanceof HttpErrorResponse && error.status !== 401) {
        notifications.error(describeHttpError(error));
      }
      return throwError(() => error);
    }),
  );
};
