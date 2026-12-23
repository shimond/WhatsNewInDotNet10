// With .NET 10 cookie auth, API calls get a real 401 / 403 instead of a 302 to an HTML page,
// so the interceptor can simply trust the status code.
// Same origin: the browser sends the cookie by itself. withCredentials is needed only
// when the API is on another origin.
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);
  return next(req).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status === 401) router.navigate(['/login']);
      if (err.status === 403) router.navigate(['/forbidden']);
      return throwError(() => err);
    })
  );
};
