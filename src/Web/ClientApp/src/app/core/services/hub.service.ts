import { inject, Injectable } from '@angular/core';
import {
    BehaviorSubject, EMPTY, from, fromEventPattern,
    lastValueFrom,
    merge,
    Observable,
    shareReplay,
    switchMap,
    take,
} from "rxjs";
import { catchError, filter, tap } from "rxjs/operators";
import {
    HubConnectionState,
    IHttpConnectionOptions,
} from "@microsoft/signalr";
import * as signalR from '@microsoft/signalr';
import { OidcSecurityService } from "angular-auth-oidc-client";
import { environment } from 'src/environments/environment';

@Injectable({
    providedIn: 'root'
})
export class HubService {

    #authStore = inject(OidcSecurityService);

    #connectionState$ = new BehaviorSubject<HubConnectionState>(HubConnectionState.Disconnected);
    #options: IHttpConnectionOptions = {
        accessTokenFactory: async () => lastValueFrom(this.#authStore.getAccessToken()),
    };

    protected hubConnection!: signalR.HubConnection;
    readonly connected$ = new BehaviorSubject<boolean>(false);
    readonly error$ = new BehaviorSubject<boolean>(false);
    readonly attempted$ = merge(this.connected$, this.error$).pipe(
        filter(Boolean),
        take(1),
        shareReplay({
            bufferSize: 1,
            refCount: false,
        })
    );
    connectionState$ = this.#connectionState$.asObservable();

    connect(): void {
        this.hubConnection = new signalR.HubConnectionBuilder()
            .withUrl(`${environment.url}/hub`, this.#options)
            .withKeepAliveInterval(15000)
            .withServerTimeout(60000)
            //.configureLogging(LogLevel.Error)
            .withAutomaticReconnect({
                nextRetryDelayInMilliseconds: _ => {
                    return 2000;
                },
            })
            .build();

        this.hubConnection.onclose(error => {
            console.log('error')
            this.connected$.next(false);
            this.#connectionState$.next(this.hubConnection.state);
            this.error$.next(!!error);
        });
        this.hubConnection.onreconnecting(_ => {
            console.log('reconnecting')
            this.connected$.next(false);
            this.#connectionState$.next(this.hubConnection.state);
            this.error$.next(true);
        });
        this.hubConnection.onreconnected(() => {
            console.log('connected')
            this.connected$.next(true);
            this.#connectionState$.next(this.hubConnection.state);
            this.error$.next(false);
        });
        this.hubConnection
            .start()
            .then((x: any) => {
                console.log('connection started', x);
                this.connected$.next(true);
                this.#connectionState$.next(this.hubConnection.state);
                this.error$.next(false);
            })
            .catch(() => {
                console.log('connection stopped', this.hubConnection);
                this.connected$.next(false);
                this.#connectionState$.next(this.hubConnection.state);
                this.error$.next(true);
                this.hubConnection.stop();
            });
    }

    listenToEvent$<T>(eventName: string): Observable<T> {
        return this.connected$.pipe(
            filter(connected => !!this.hubConnection && connected),
            switchMap(_ =>
                fromEventPattern<T>(
                    handler => this.hubConnection.on(eventName, handler),
                    handler => this.hubConnection.off(eventName, handler)
                )
            )
        );
    }

    invoke<T>(methodName: string, ...args: unknown[]): Observable<T> {
        return this.connected$.pipe(
            //filter(Boolean),
            tap(_ => console.log('data ' + _)),
            switchMap(_ =>
                from(this.hubConnection.invoke<T>(methodName, ...args)).pipe(
                    catchError(error => {
                        console.error(`Error invoking ${methodName}:`, error);
                        return EMPTY;
                    })
                )
            )
        );
    }

    protected disconnect(): void {
        if (this.hubConnection) {
            void this.hubConnection.stop();
        }
    }
}
