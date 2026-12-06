import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { tap } from 'rxjs';
import { tokenStorage } from '../../api/token-storage';
import { AuthStore } from './auth-store';

const API_PREFIX = '/api/';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthStore);
  const token = tokenStorage.get();

  if (!token || !request.url.startsWith(API_PREFIX)) return next(request);

  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })).pipe(
    tap({
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 401) auth.expireSession();
      },
    }),
  );
};
