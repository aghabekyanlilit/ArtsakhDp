import { Inject, Injectable } from '@angular/core';
import { HttpInterceptor, HttpRequest, HttpHandler, HttpEvent, HttpErrorResponse, HttpResponse } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, map, switchMap } from 'rxjs/operators';
import { OidcSecurityService } from 'angular-auth-oidc-client';

@Injectable({
  providedIn: 'root'
})
export class AuthorizeInterceptor implements HttpInterceptor {
  loginUrl: string;

  constructor(
    private securityService: OidcSecurityService,
    @Inject('BASE_URL') baseUrl: string) {
    this.loginUrl = `${baseUrl}Identity/Account/Login`;
  }

  intercept(request: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    return this.securityService.getAccessToken().pipe(
      switchMap((token) => {
        const authRequest = token ? this.addTokenToHeader(request, token) : request;

        return next.handle(authRequest).pipe(
          catchError((error: HttpErrorResponse) => {
            if (error.status === 401 || error.status === 403) {
              console.warn('Unauthorized, redirecting to login...');
              window.location.href = `${this.loginUrl}?ReturnUrl=${window.location.pathname}`;
            }
            return throwError(() => error);
          }),
          map((event: HttpEvent<any>) => {
            if (event instanceof HttpResponse && event.url?.startsWith(this.loginUrl)) {
              console.warn('Redirect response detected, forcing login redirect...');
              window.location.href = `${this.loginUrl}?ReturnUrl=${window.location.pathname}`;
            }
            return event;
          })
        );
      })
    );
  }

  private addTokenToHeader(request: HttpRequest<any>, token: string): HttpRequest<any> {
    return request.clone({
      headers: request.headers.set('Authorization', 'Bearer ' + token)
    });
  }
}
