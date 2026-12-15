import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { AuthService } from './auth.service';

/**
 * Pages with this guard need a logged-in user, otherwise the router goes to /login.
 * This only improves the experience: the real protection is on the API ([Authorize]),
 * because anyone can change JavaScript in their own browser.
 */
export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.token() ? true : inject(Router).createUrlTree(['/login']);
};
