import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
import { PaginatedListOfRepublicResponse, RepublicResponse } from '../../../web-api-client';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { ActivatedRoute, Router } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, map, switchMap, tap } from 'rxjs/operators';
import { concatMap, delay, finalize, of } from 'rxjs';
import { MatIcon } from '@angular/material/icon';
import { MatButton, MatIconButton } from '@angular/material/button';
import { NgIf } from '@angular/common';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { RepublicUpsertComponent } from './republic-upsert/republic-upsert.component';
import { AddressesService } from '../addresses.service';
import { PageLoaderComponent } from '../../../shared/page-loader/page-loader.component';
import { MatTooltip } from '@angular/material/tooltip';

@Component({
  selector: 'app-republics',
  standalone: true,
  imports: [
    MatIcon,
    MatIconButton,
    MatPaginator,
    MatTableModule,
    NgIf,
    TranslatePipe,
    MatButton,
    PageLoaderComponent,
    MatTooltip,
  ],
  templateUrl: './republics.component.html',
  styleUrl: './republics.component.css',
})
export class RepublicsComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private dialog = inject(MatDialog);
  private addresses = inject(AddressesService);
  private translate = inject(TranslateService);
  displayedColumns = ['name', 'disableTime', 'actions'];
  dataSource = new MatTableDataSource<RepublicResponse>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  isLoading = signal<boolean>(false);
  length = 100;
  pageSize = 5;
  pageIndex = 0;

  ngOnInit() {
    this.isLoading.set(true);
    this.translate.onLangChange
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        switchMap((_) => {
          this.router.navigated = false;
          return this.router.navigate([], {
            queryParams: this.activatedRoute.snapshot.queryParams,
          });
        }),
      )
      .subscribe();

    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((data: any) => data.paginatedList as PaginatedListOfRepublicResponse),
        tap((data) => {
          const queryParams = this.activatedRoute.snapshot.queryParams;

          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<RepublicResponse>(data.items);
          } else {
            this.dataSource.data = data.items;
          }

          this.pageSize = queryParams['pageSize'] || 5;
          this.pageIndex = data.pageNumber - 1;
          this.length = data.totalCount;
        }),
        switchMap((data) => {
          if (this.isLoading()) {
            return of(data).pipe(
              delay(1000),
              tap(() => this.isLoading.set(false)),
            );
          }
          return of(data);
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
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
        pageSize: this.pageSize,
      },
      queryParamsHandling: 'merge',
    });
    this.isLoading.set(false);
  }

  upsert(republic?: RepublicResponse) {
    this.isLoading.set(true);
    let request$ = !!republic ? this.addresses.getRepublicById(republic.id) : of(null);

    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.isLoading.set(false)),
        switchMap((res) => {
          return this.dialog
            .open(RepublicUpsertComponent, {
              data: res,
              disableClose: true,
              minWidth: '50vw',
            })
            .afterClosed();
        }),
        filter((res) => !!res),
        concatMap((_) => {
          this.router.navigated = false;
          return this.router.navigate([], {
            queryParams: this.activatedRoute.snapshot.queryParams,
          });
        }),
      )
      .subscribe();
  }

  changeStatus(republic: RepublicResponse) {
    this.isLoading.set(true);

    this.addresses
      .changeRepublicStatus(republic.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.isLoading.set(false)),
        concatMap((_) => {
          this.router.navigated = false;
          return this.router.navigate([], {
            queryParams: this.activatedRoute.snapshot.queryParams,
          });
        }),
      )
      .subscribe();
  }
}
