import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatIcon } from '@angular/material/icon';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { NgIf } from '@angular/common';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ActivatedRoute, Router } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { AddressesService } from '../addresses.service';
import { PaginatedListOfProvinceResponse, ProvinceResponse } from '../../../web-api-client';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, map, switchMap, tap } from 'rxjs/operators';
import { concatMap, delay, finalize, of } from 'rxjs';
import { ProvinceUpsertComponent } from './province-upsert/province-upsert.component';
import { MatTooltip } from '@angular/material/tooltip';
import { PageLoaderComponent } from '../../../shared/page-loader/page-loader.component';

@Component({
  selector: 'app-provinces',
  standalone: true,
  imports: [
    MatButton,
    MatIcon,
    MatIconButton,
    MatPaginator,
    MatTableModule,
    NgIf,
    TranslatePipe,
    MatTooltip,
    PageLoaderComponent,
  ],
  templateUrl: './provinces.component.html',
  styleUrl: './provinces.component.css',
})
export class ProvincesComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private dialog = inject(MatDialog);
  private addresses = inject(AddressesService);
  private translate = inject(TranslateService);
  displayedColumns = ['name', 'republic', 'disableTime', 'actions'];
  dataSource = new MatTableDataSource<ProvinceResponse>([]);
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
        map((data: any) => data.paginatedList as PaginatedListOfProvinceResponse),
        tap((data) => {
          const queryParams = this.activatedRoute.snapshot.queryParams;

          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<ProvinceResponse>(data.items);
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

  upsert(province?: ProvinceResponse) {
    this.isLoading.set(true);
    let request$ = !!province ? this.addresses.getProvinceById(province.id) : of(null);

    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.isLoading.set(false)),
        switchMap((res) => {
          return this.dialog
            .open(ProvinceUpsertComponent, {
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

  changeStatus(province: ProvinceResponse) {
    this.isLoading.set(true);

    this.addresses
      .changProvinceStatus(province.id)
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
