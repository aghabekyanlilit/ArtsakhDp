import { Injectable, Injector } from '@angular/core';
import {
    HttpEvent,
    HttpHandler,
    HttpInterceptor,
    HttpRequest,
    HttpErrorResponse,
} from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { SnackbarService } from '../services/snackbar.service';
import { TranslateService } from '@ngx-translate/core';

@Injectable()
export class NetworkInterceptor implements HttpInterceptor {
    constructor(private injector: Injector) { }

    intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
        return next.handle(request).pipe(
            catchError((error: HttpErrorResponse) => {
                // status 0 and !navigator.onLine indicate a network/CORS error, 
                // typically meaning there is no internet connection
                if (error.status === 0 || !navigator.onLine) {
                    const snackbarService = this.injector.get(SnackbarService);
                    const translateService = this.injector.get(TranslateService);

                    snackbarService.error(
                        translateService.instant('serverErrors.offline')
                    );
                }

                return throwError(() => error);
            })
        );
    }
}
