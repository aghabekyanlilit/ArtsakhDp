import { Component, DestroyRef, inject, OnInit, ViewChild} from '@angular/core';
import {MatButton, MatIconButton} from "@angular/material/button";
import { MatTableDataSource, MatTableModule
} from "@angular/material/table";
import {MatIcon} from "@angular/material/icon";
import {MatPaginator, PageEvent} from "@angular/material/paginator";
import {NgIf} from "@angular/common";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {ActivatedRoute, Router} from "@angular/router";
import {MatDialog} from "@angular/material/dialog";
import {AddressesService} from "../addresses.service";
import {
  CommunityResponse,
  PaginatedListOfCommunityResponse
} from "../../../web-api-client";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {filter, map, switchMap, tap} from "rxjs/operators";
import {concatMap, finalize, of} from "rxjs";
import {CommunityUpsertComponent} from "./community-upsert/community-upsert.component";
import {LoaderComponent} from "../../../shared/loader/loader.component";
import {MatTooltip} from "@angular/material/tooltip";

@Component({
  selector: 'app-communities',
  standalone: true,
  imports: [
    MatButton,
    MatIcon,
    MatIconButton,
    MatPaginator,
    MatTableModule,
    NgIf,
    TranslatePipe,
    LoaderComponent,
    MatTooltip
  ],
  templateUrl: './communities.component.html',
  styleUrl: './communities.component.css'
})
export class CommunitiesComponent implements OnInit{
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private dialog = inject(MatDialog);
  private addresses = inject(AddressesService);
  private translate = inject(TranslateService);
  displayedColumns = ['name', 'province', 'republic', 'disableTime', 'actions'];
  dataSource = new MatTableDataSource<CommunityResponse>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  isLoading = false;
  length = 100;
  pageSize = 5;
  pageIndex = 0;

  ngOnInit() {
    this.translate.onLangChange.pipe(
      takeUntilDestroyed(this.destroyRef),
      concatMap(_ => {
        this.router.navigated = false;
        return this.router.navigate([], { queryParams: this.activatedRoute.snapshot.queryParams });
      })
    ).subscribe()

    this.activatedRoute.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((data: any) => data.paginatedList as PaginatedListOfCommunityResponse),
      tap(data=>{
        this.isLoading = true;
        const queryParams = this.activatedRoute.snapshot.queryParams

        if (!this.dataSource) {
          this.dataSource = new MatTableDataSource<CommunityResponse>(data.items);
        } else {
          this.dataSource.data = data.items;
        }

        this.pageSize = queryParams['pageSize'] || 5;
        this.pageIndex = data.pageNumber - 1;
        this.length = data.totalCount;
        this.isLoading = false;
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }

  onPageChange(event: PageEvent) {
    this.isLoading = true;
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
  }

  upsert(community?: CommunityResponse){
    this.isLoading = true;
    let request$ = !!community
      ? this.addresses.getCommunityById(community.id) : of(null);

    request$.pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(() => this.isLoading = false),
      switchMap(res => {
        return this.dialog.open(CommunityUpsertComponent, {
          data: res,
          disableClose: true,
          minWidth: "50vw"
        }).afterClosed()
      }),
      filter(res => !!res),
      concatMap(_ => {
        this.router.navigated = false;
        return this.router.navigate([], { queryParams: this.activatedRoute.snapshot.queryParams });
      })
    ).subscribe()
  }

  changeStatus(community: CommunityResponse){
    this.isLoading = true;

    this.addresses.changCommunityStatus(community.id).pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(() => this.isLoading = false),
      concatMap(_ => {
        this.router.navigated = false;
        return this.router.navigate([], { queryParams: this.activatedRoute.snapshot.queryParams });
      })
    ).subscribe()
  }
}
