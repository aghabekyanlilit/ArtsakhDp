import {Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {provideNativeDateAdapter} from "@angular/material/core";
import {NavigationCancel, NavigationEnd, NavigationError, NavigationStart, Router} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {filter, map, tap} from "rxjs/operators";

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  providers: [provideNativeDateAdapter()],
})
export class AppComponent implements OnInit{
  title = 'app';
  loading = signal(false);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  ngOnInit() {
    this.router.events.pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(event => {
        if (event instanceof NavigationStart) {
          this.loading.set(true);
        } else if (event instanceof NavigationEnd || event instanceof NavigationCancel
            || event instanceof NavigationError) {
          this.loading.set(false);
        }
      })
    ).subscribe();
  }
}
