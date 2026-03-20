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
    private static lastShownTimestamp = 0;
    private readonly debounceProgress = 2000; // 2 seconds

    constructor(private injector: Injector) { }

    intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
        if (!navigator.onLine) {
            this.showOfflineSnackbar();
            const error = new HttpErrorResponse({
                error: 'Offline',
                status: 0,
                statusText: 'Offline',
                url: request.url
            });
            (error as any).handledGlobally = true;
            return throwError(() => error);
        }

        return next.handle(request).pipe(
            catchError((error: HttpErrorResponse) => {
                // status 0 and !navigator.onLine indicate a network/CORS error, 
                // typically meaning there is no internet connection
                if (error.status === 0 || !navigator.onLine) {
                    this.showOfflineSnackbar();
                    // Mark error as handled so components can avoid showing duplicate/ugly messages
                    (error as any).handledGlobally = true;
                }

                return throwError(() => error);
            })
        );
    }

    private showOfflineSnackbar() {
        const now = Date.now();
        if (now - NetworkInterceptor.lastShownTimestamp > this.debounceProgress) {
            NetworkInterceptor.lastShownTimestamp = now;
            const snackbarService = this.injector.get(SnackbarService);
            const translateService = this.injector.get(TranslateService);

            snackbarService.error(
                translateService.instant('serverErrors.offline')
            );
        }
    }
}
