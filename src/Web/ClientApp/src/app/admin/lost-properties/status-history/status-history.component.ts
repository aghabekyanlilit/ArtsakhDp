import {Component, inject, OnInit, signal, ViewChild} from '@angular/core';
import {MatTableDataSource, MatTableModule} from "@angular/material/table";
import {TranslateModule} from "@ngx-translate/core";
import {DatePipe} from "@angular/common";
import {
  PaginatedListOfVerificationStatusHistoryResponse, VerificationStatus
} from "../../../web-api-client";
import {concatMap, finalize, Subject, takeUntil} from "rxjs";
import {ActivatedRoute, Router} from "@angular/router";
import {MatPaginator, PageEvent} from "@angular/material/paginator";
import {map, tap} from "rxjs/operators";
import {MatIcon} from "@angular/material/icon";
import {VerificationStatusComponent} from "../../../shared/verification-status/verification-status.component";
import {BreadcrumbService} from "../../../shared/breadcrumb/breadcrumb.service";
import {LostPropertiesService} from "../lost-properties.service";
import {InformationType} from "../../../auth-api-client";

@Component({
  selector: 'app-status-history',
  standalone: true,
  imports: [MatTableModule, TranslateModule, DatePipe, MatPaginator, VerificationStatusComponent],
  templateUrl: './status-history.component.html',
  styleUrl: './status-history.component.css'
})
export class StatusHistoryComponent implements OnInit {
  #route = inject(ActivatedRoute);
  #router = inject(Router);
  #breadcrumb = inject(BreadcrumbService);
  #lostProperties = inject(LostPropertiesService);
  isLoading = signal(true);
  columnDefinitions = ['datetime', 'previousStatus', 'newStatus', 'comment',  'changedBy'];
  dataSource = new MatTableDataSource<PaginatedListOfVerificationStatusHistoryResponse>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  private _onDestroy = new Subject<void>();

  length = 50;
  pageSize = 10;
  pageIndex = 0;
  pageSizeOptions = [5, 10, 25];
  hidePageSize = false;
  showPageSizeOptions = true;
  showFirstLastButtons = true;
  disabled = false;
  pageEvent: PageEvent;
  handlePageEvent(e: PageEvent) {
    this.isLoading.set(true);
    this.pageEvent = e;
    this.length = e.length;
    this.pageSize = e.pageSize;
    this.pageIndex = e.pageIndex;

    // Update query params
    this.#router.navigate([], {
      relativeTo: this.#route,
      queryParams: {
        pageNumber: this.pageIndex + 1,
        pageSize: this.pageSize
      },
      queryParamsHandling: 'merge' // merge with existing query params
    });
    this.isLoading.set(false);
  }

  ngOnInit() {
    this.#route.data.pipe(
      takeUntil(this._onDestroy),
      map((data: any) => data.paginatedList),
      tap(data => {
        if (!this.dataSource) {
          this.dataSource = new MatTableDataSource<any>(data.items);
        } else {
          this.dataSource.data = data.items;
        }
        const queryParams = this.#route.snapshot.queryParams;
        console.log(this.#route.snapshot.data['type'] == InformationType.MovableProperty)
        this.pageSize = queryParams['pageSize'] || 5;
        this.pageIndex = data.pageNumber - 1;
        this.length = data.totalCount;
      }),
      map(() => this.#route.parent?.snapshot.paramMap.get('id')),
      concatMap(res => {
        if(this.#route.snapshot.data['type'] == InformationType.Building){
          return this.#lostProperties.getBuildingById(res);
        }
        else if(this.#route.snapshot.data['type'] == InformationType.Land){
          return this.#lostProperties.getLandById(res);
        }
        else if(this.#route.snapshot.data['type'] == InformationType.LegalPerson){
          return this.#lostProperties.getLegalEntityById(res);
        }
        return this.#lostProperties.getMovablePropertyById(res);
      }),
      tap(res => {
        this.#breadcrumb.setPersonName(res.code)
      }),
      finalize(() => this.isLoading.set(false))
    ).subscribe()
  }

  protected readonly VerificationStatus = VerificationStatus;
}
