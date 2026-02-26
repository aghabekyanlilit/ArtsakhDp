import {Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {
  PaginatedListOfCommunityResponse, StatisticsClient,
  StatisticsResponse
} from "../../web-api-client";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {finalize} from "rxjs";
import {ActivatedRoute, RouterLink} from "@angular/router";
import {MatCard} from "@angular/material/card";
import {TranslatePipe} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {MatDivider} from "@angular/material/divider";
import {MatButton} from "@angular/material/button";

@Component({
  selector: 'app-statistics',
  standalone: true,
  imports: [
    MatCard,
    TranslatePipe,
    MatIcon,
    MatDivider,
    MatButton,
    RouterLink
  ],
  templateUrl: './statistics.component.html',
  styleUrl: './statistics.component.css'
})
export class StatisticsComponent implements OnInit {

  #statisticsClient = inject(StatisticsClient);
  #destroyRef = inject(DestroyRef);
  isLoading = false;
  statistics = signal<StatisticsResponse>(null);

  ngOnInit(): void {
    this.#statisticsClient.statistics_GetStatistics().pipe(
      takeUntilDestroyed(this.#destroyRef),
      tap(data => {
        this.isLoading = true;
        this.statistics.set(data);
        this.isLoading = false;
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }

}
