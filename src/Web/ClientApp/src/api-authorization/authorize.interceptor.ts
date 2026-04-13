import { Inject, Injectable } from '@angular/core';
import {
  HttpInterceptor,
  HttpRequest,
  HttpHandler,
  HttpEvent,
  HttpErrorResponse,
  HttpResponse,
} from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, map, switchMap, take, tap } from 'rxjs/operators';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { environment } from '../environments/environment';

@Injectable({
  providedIn: 'root',
})
export class AuthorizeInterceptor implements HttpInterceptor {
  loginUrl: string;

  constructor(private securityService: OidcSecurityService) {
    this.loginUrl = `${environment.auth_url}/Identity/Account/Login`;
  }

  intercept(request: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    const currentHref = window.location.href;
    const alreadyOnLogin = currentHref.startsWith(this.loginUrl);

    return this.securityService.getAccessToken().pipe(
      switchMap((token) => {
        const authRequest = token ? this.addTokenToHeader(request, token) : request;

        return next.handle(authRequest).pipe(
          catchError((error: HttpErrorResponse) => {
            if ((error.status === 401 || error.status === 403) && !alreadyOnLogin) {
              return this.securityService.isAuthenticated$.pipe(
                take(1),
                switchMap((authenticated) => {
                  if (!authenticated.isAuthenticated || error.status === 401) {
                    return this.securityService.logoffAndRevokeTokens().pipe(
                      tap(() => {
                        const returnUrl = encodeURIComponent(window.location.href);
                        window.location.href = `${this.loginUrl}?ReturnUrl=${returnUrl}`;
                      })
                    );
                  }
                  return throwError(() => error);
                })
              );
            }

            return throwError(() => error);
          }),
          map((event: HttpEvent<any>) => {
            if (event instanceof HttpResponse && event.url?.startsWith(this.loginUrl) && !alreadyOnLogin) {
              const returnUrl = encodeURIComponent(window.location.href);
              console.warn('Redirect response detected, forcing login redirect...');
              window.location.href = `${this.loginUrl}?ReturnUrl=${returnUrl}`;
            }
            return event;
          }),
        );
      }),
    );
  }

  private addTokenToHeader(request: HttpRequest<any>, token: string): HttpRequest<any> {
    return request.clone({
      headers: request.headers.set('Authorization', 'Bearer ' + token),
    });
  }
}
