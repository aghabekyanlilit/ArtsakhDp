import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { StatisticsClient, StatisticsResponse } from '../../web-api-client';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { delay, tap } from 'rxjs/operators';
import { finalize } from 'rxjs';
import { RouterLink } from '@angular/router';
import { MatCard } from '@angular/material/card';
import { TranslatePipe } from '@ngx-translate/core';
import { MatIcon } from '@angular/material/icon';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';

@Component({
  selector: 'app-statistics',
  standalone: true,
  imports: [MatCard, TranslatePipe, MatIcon, RouterLink, PageLoaderComponent],
  templateUrl: './statistics.component.html',
  styleUrl: './statistics.component.css',
})
export class StatisticsComponent implements OnInit {
  #statisticsClient = inject(StatisticsClient);
  #destroyRef = inject(DestroyRef);
  isLoading = signal(false);
  statistics = signal<StatisticsResponse>(null);

  ngOnInit(): void {
    this.isLoading.set(true);
    this.#statisticsClient
      .statistics_GetStatistics()
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((data) => {
          this.statistics.set(data);
        }),
        delay(1000),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }
}
