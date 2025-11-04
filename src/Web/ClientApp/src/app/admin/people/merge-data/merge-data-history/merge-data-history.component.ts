import {ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal, ViewChild} from '@angular/core';
import {DatePipe, NgIf} from "@angular/common";
import {MatTableDataSource, MatTableModule} from "@angular/material/table";
import {MatIcon} from "@angular/material/icon";
import {MatIconButton} from "@angular/material/button";
import {MatPaginator, PageEvent} from "@angular/material/paginator";
import {TranslatePipe} from "@ngx-translate/core";
import {VerificationStatusComponent} from "../../../../shared/verification-status/verification-status.component";
import {ActivatedRoute, Router} from "@angular/router";
import { PaginatedListOfPersonMergeHistoryResponse,
  PersonMergeHistoryResponse
} from "../../../../web-api-client";
import {FormGroup} from "@angular/forms";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {finalize} from "rxjs";

@Component({
  selector: 'app-merge-data-history',
  standalone: true,
  imports: [
    DatePipe,
    MatTableModule,
    MatIcon,
    MatIconButton,
    MatPaginator,
    TranslatePipe
  ],
  templateUrl: './merge-data-history.component.html',
  styleUrl: './merge-data-history.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class MergeDataHistoryComponent implements OnInit{
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  displayedColumns = ['date', 'ssn', 'name', 'modifierName'];
  dataSource = signal<PersonMergeHistoryResponse[]>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  filterForm: FormGroup;
  isLoading = signal<boolean>(false);
  length = 100;
  pageSize = 5;
  pageIndex = 0;

  ngOnInit() {
    this.activatedRoute.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((data: any) => data.paginatedList as PaginatedListOfPersonMergeHistoryResponse),
      tap(data=>{
        this.isLoading.set(true);
        this.dataSource.set(data.items);
        this.pageSize = this.activatedRoute.snapshot.queryParams['pageSize'] || 5;
        this.pageIndex = data.pageNumber - 1;
        this.length = data.totalCount;
        this.isLoading.set(false);
      }),
      finalize(() => this.isLoading.set(false))
    ).subscribe();
  }

  onPageChange(event: PageEvent) {
    this.isLoading.set(true);
    this.pageIndex = event.pageIndex;
    this.pageSize = event.pageSize;

    // Update query params
    this.router.navigate([], {
      relativeTo: this.activatedRoute,
      queryParams: {
        pageNumber: this.pageIndex + 1,
        pageSize: this.pageSize
      },
      queryParamsHandling: 'merge'
    });
    this.isLoading.set(false);
  }
}
