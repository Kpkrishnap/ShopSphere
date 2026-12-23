import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, finalize, switchMap, throwError } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { LoadingService, NotificationService } from '../services/notification.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const token = auth.accessToken;

  const cloned = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` }, withCredentials: true })
    : req;

  return next(cloned);
};

export const loadingInterceptor: HttpInterceptorFn = (req, next) => {
  const loading = inject(LoadingService);
  loading.begin();
  return next(req).pipe(finalize(() => loading.end()));
};

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const notify = inject(NotificationService);
  const router = inject(Router);

  return next(req).pipe(
    catchError((err: HttpErrorResponse) => {
      const isAuthEndpoint = req.url.includes('/auth/login')
        || req.url.includes('/auth/refresh')
        || req.url.includes('/auth/register')
        || req.url.includes('/auth/logout');

      if (err.status === 401 && !isAuthEndpoint && auth.refreshToken) {
        return auth.refreshAccessTokenSingleFlight().pipe(
          switchMap(newAccessToken => {
            const retried = req.clone({
              setHeaders: { Authorization: `Bearer ${newAccessToken}` },
              withCredentials: true
            });
            return next(retried);
          }),
          catchError(() => {
            auth.clearSession();
            router.navigate(['/auth/login']);
            return throwError(() => err);
          })
        );
      }

      if (err.status === 401 && !isAuthEndpoint) {
        auth.clearSession();
        router.navigate(['/auth/login']);
        return throwError(() => err);
      }

      if (err.status !== 401 || req.url.includes('/auth/login')) {
        const apiMessage = err.error?.message || err.message || 'An unexpected error occurred.';
        if (err.status !== 404) {
          notify.error(apiMessage);
        }
      }

      return throwError(() => err);
    })
  );
};
