// src/app/core/auth/role.guard.ts
import { inject } from '@angular/core';
import { CanMatchFn, RedirectCommand, Router } from '@angular/router';
import { AuthStore } from './auth.store';

export const canMatchClaimant: CanMatchFn = () => {
  const auth = inject(AuthStore);
  const router = inject(Router);
  return auth.persona() === 'CLAIMANT' ? true : new RedirectCommand(router.parseUrl('/workbench'));
};

export const canMatchStaff: CanMatchFn = () => {
  const auth = inject(AuthStore);
  const router = inject(Router);
  return auth.persona() === 'STAFF' ? true : new RedirectCommand(router.parseUrl('/claims'));
};