import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { API_BASE_URL } from '../constants/api.constants';
import { AuthService } from '../services/auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const accessToken = authService.getAccessToken();
  const isPublicAuthRequest =
    request.url.endsWith('/auth/login') ||
    request.url.endsWith('/auth/forgot-password') ||
    request.url.endsWith('/auth/reset-password');
  const shouldAttachToken = accessToken !== null && request.url.startsWith(API_BASE_URL) && !isPublicAuthRequest;

  const authorizedRequest = shouldAttachToken
    ? request.clone({
        setHeaders: {
          Authorization: `Bearer ${accessToken}`
        }
      })
    : request;

  return next(authorizedRequest).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        !isPublicAuthRequest
      ) {
        authService.clearSession();
        void router.navigate(['/auth/login'], {
          queryParams: { redirectUrl: router.url }
        });
      }

      return throwError(() => error);
    })
  );
};
