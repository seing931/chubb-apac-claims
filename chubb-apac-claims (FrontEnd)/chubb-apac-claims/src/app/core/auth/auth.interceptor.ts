// src/app/core/auth/auth.interceptor.ts
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthStore } from './auth.store';

export const apacAuthInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthStore);

  if (!req.url.startsWith('/api/')) {
    return next(req);
  }

  const enriched = req.clone({
    setHeaders: {
      'X-APAC-Market': auth.activeMarket(),
      'X-User-Persona': auth.persona(),
      Authorization: `Bearer mock-token-${auth.currentUserId()}`,
    },
  });

  return next(enriched);
};