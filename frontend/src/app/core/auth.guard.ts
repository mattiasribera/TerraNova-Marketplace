import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { Role } from './panel.models';

/** First page of the panel for each role. */
const HOME: Record<Role, string> = {
  Anunciante: '/panel',
  Admin: '/panel/admin/verificaciones',
  Agente: '/panel/consultas',
};

/**
 * Only a UX guard: it hides pages the user cannot use.
 * Real protection is enforced by the API ([Authorize(Roles = ...)]).
 */
export function roleGuard(...roles: Role[]): CanActivateFn {
  return (_route, state) => {
    const auth = inject(AuthService);
    const router = inject(Router);
    const role = auth.role();
    if (!role) return router.createUrlTree(['/ingresar'], { queryParams: { volver: state.url } });
    if (roles.length === 0 || roles.includes(role)) return true;
    // Send each role to its own home (never back to a page it cannot open, which would loop)
    return router.parseUrl(HOME[role] ?? '/');
  };
}
