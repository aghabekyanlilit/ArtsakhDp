import {Component, inject, OnInit, ViewChild} from '@angular/core';
import {ConfirmDialogComponent} from "../../../shared/confirm-dialog/confirm-dialog.component";
import {Messages} from "../../../core/constants/messages";
import {concatMap, filter, finalize, Subject, takeUntil} from "rxjs";
import {MatDialog} from "@angular/material/dialog";
import {TranslateModule, TranslateService} from "@ngx-translate/core";
import {UserService} from "../../user/user.service";
import {ActivatedRoute, Router} from "@angular/router";
import {MatTableDataSource, MatTableModule} from "@angular/material/table";
import {CustomerResponse, UserProgressStatus} from "../../../auth-api-client";
import {MatPaginator, MatPaginatorModule, PageEvent} from "@angular/material/paginator";
import {MatIconModule} from "@angular/material/icon";
import {MatTooltipModule} from "@angular/material/tooltip";
import {MatButton, MatIconButton} from "@angular/material/button";
import {DatePipe, NgForOf} from "@angular/common";
import {map, tap} from "rxjs/operators";
import {MatMenuModule} from "@angular/material/menu";
import {MatCheckbox} from "@angular/material/checkbox";
import {FormsModule} from "@angular/forms";

@Component({
  selector: 'app-disabled-people',
  standalone: true,
  imports: [MatTableModule, TranslateModule, MatPaginatorModule, MatIconModule, MatTooltipModule, MatIconButton, DatePipe, MatMenuModule, MatCheckbox, FormsModule, MatButton, NgForOf],
  templateUrl: './disabled-people.component.html',
  styleUrl: './disabled-people.component.css'
})
export class DisabledPeopleComponent implements OnInit {
  #dialog = inject(MatDialog);
  #translate = inject(TranslateService);
  #user = inject(UserService);
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  isLoading = false;
  dataSource = new MatTableDataSource<CustomerResponse>([]);

  private _onDestroy = new Subject<void>();


  @ViewChild(MatPaginator) paginator: MatPaginator;
  length = 50;
  pageSize = 10;
  pageIndex = 0;
  pageSizeOptions = [5, 10, 25];
  hidePageSize = false;
  showPageSizeOptions = true;
  showFirstLastButtons = true;
  disabled = false;
  pageEvent: PageEvent;

  columnDefinitions = [
    {def: "fullname", visible: true},
    {def: "socialCard", visible: true},
    {def: "identityDocumentNumber", visible: true},
    {def: "birthdate", visible: true},
    {def: "registrationAddress", visible: true},
    {def: "email", visible: true},
    {def: "isPreverified", visible: true},
    {def: "actions", visible: true}
  ];

  getDisplayedColumns(): string[] {
    return this.columnDefinitions.filter(cd => cd.visible).map(cd => cd.def);
  }
  restorePerson(data: any) {
    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(Messages.RESTORE_PERSON, {name: data.fullName});

    dialogRef.afterClosed().pipe(
      takeUntil(this._onDestroy),
      filter(res => !!res),
      concatMap(x => this.#user.enable(data.userId)),
      concatMap(_ => {
        this.#router.navigated = false;
        return this.#router.navigate([], {queryParams: this.#activatedRoute.snapshot.queryParams});
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }

  handlePageEvent(e: PageEvent) {
    this.isLoading = true;
    this.pageEvent = e;
    this.length = e.length;
    this.pageSize = e.pageSize;
    this.pageIndex = e.pageIndex;

    // Update query params
    this.#router.navigate([], {
      relativeTo: this.#activatedRoute,
      queryParams: {
        pageNumber: this.pageIndex + 1,
        pageSize: this.pageSize
      },
      queryParamsHandling: 'merge' // merge with existing query params
    });
    this.isLoading = false;
  }

  ngOnInit() {
    this.#activatedRoute.data.pipe(
      takeUntil(this._onDestroy),
      map((data: any) => data.paginatedList),
      tap(data => {
        if (!this.dataSource) {
          this.dataSource = new MatTableDataSource<any>(data.items);
        } else {
          this.dataSource.data = data.items;
        }
        const queryParams = this.#activatedRoute.snapshot.queryParams;

        this.pageSize = queryParams['pageSize'] || 5;
        this.pageIndex = data.pageNumber - 1;
        this.length = data.totalCount;
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }
  checkQueryParams(query: any) {
    return !!query.firstname || !!query.lastname || !!query.middlename || !!query.email || !!query.phoneNumber
      || !!query.socialCard || !!query.identityDocumentType || !!query.identityDocumentNumber
      || !!query.birthdateStart || !!query.birthdateEnd || !!query.republicId || !!query.provinceId
      || !!query.communityId || !!query.streetAndNumber;
  }


  protected readonly UserProgressStatus = UserProgressStatus;
}
