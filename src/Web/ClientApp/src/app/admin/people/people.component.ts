import {Component, inject, OnInit, signal, ViewChild} from '@angular/core';
import {FormControl, FormGroup, FormsModule, ReactiveFormsModule} from "@angular/forms";
import {MatButtonModule} from "@angular/material/button";
import {MatTableDataSource, MatTableModule} from "@angular/material/table";
import {MatCheckboxModule} from "@angular/material/checkbox";
import {MatDividerModule} from "@angular/material/divider";
import {MatSidenavModule} from "@angular/material/sidenav";
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatIconModule} from "@angular/material/icon";
import {MatInputModule} from "@angular/material/input";
import {MatMenuModule} from "@angular/material/menu";
import {MatPaginator, MatPaginatorModule, PageEvent} from "@angular/material/paginator";
import {MatSelectModule} from "@angular/material/select";
import {MatTabsModule} from "@angular/material/tabs";
import {DatePipe, NgTemplateOutlet} from "@angular/common";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {ActivatedRoute, Router} from "@angular/router";
import {MatDialog} from "@angular/material/dialog";
import {concatMap, debounceTime, filter, finalize, Subject, takeUntil} from "rxjs";
import {IdentityDocumentType} from "../../web-api-client";
import {Role} from "../../core/enums/role.enum";
import {MatTooltipModule} from "@angular/material/tooltip";
import {map, tap} from "rxjs/operators";
import {CustomerResponse, UserProgressStatus} from "../../auth-api-client";
import {AddressFormComponent} from "../../shared/address-form/address-form.component";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {MatDatepicker, MatDatepickerInput, MatDatepickerToggle} from "@angular/material/datepicker";
import {TranslateDataComponent} from "./translate-data/translate-data.component";
import {ConfirmDialogComponent} from "../../shared/confirm-dialog/confirm-dialog.component";
import {Messages} from "../../core/constants/messages";
import {UserService} from "../user/user.service";

export interface StatusTab {
  tab: number,
  status: UserProgressStatus,
  icon: string,
}

@Component({
  selector: 'app-people',
  standalone: true,
  imports: [
    FormsModule,
    MatButtonModule,
    MatTableModule,
    MatSidenavModule,
    MatFormFieldModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatIconModule,
    MatSelectModule,
    MatMenuModule,
    MatDividerModule,
    MatTabsModule,
    MatTooltipModule,
    MatPaginatorModule,
    MatCheckboxModule,
    NgTemplateOutlet,
    MatInputModule,
    DatePipe,
    AddressFormComponent,
    NgxIntlTelInputModule,
    MatDatepicker,
    MatDatepickerInput,
    MatDatepickerToggle
  ],
  templateUrl: './people.component.html',
  styleUrl: './people.component.css'
})
export class PeopleComponent implements OnInit {
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  showFiller = false;
  #dialog = inject(MatDialog);
  #translate = inject(TranslateService);
  #user = inject(UserService);
  filterForm: FormGroup;

  private _onDestroy = new Subject<void>();
  isLoading = false;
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

  dataSource = new MatTableDataSource<CustomerResponse>([]);
  selectedIndex = signal<number>(0);
  filterDrawerOpened = signal<boolean>(false);

  roles = Object.values(Role);
  statusTabs: StatusTab[] = [
    {
      tab: 0,
      status: UserProgressStatus.InitialProfileCompleted,
      icon: 'hourglass_empty'
    },
    {
      tab: 1,
      status: UserProgressStatus.Completed,
      icon: 'inbox'
    },
    {
      tab: 2,
      status: UserProgressStatus.InProgress,
      icon: 'autorenew'
    },
    {
      tab: 3,
      status: UserProgressStatus.UnderReview,
      icon: 'rule'
    },
    {
      tab: 4,
      status: UserProgressStatus.Approved,
      icon: 'task_alt'
    },
    {
      tab: 5,
      status: UserProgressStatus.Rejected,
      icon: 'highlight_off'
    }
  ]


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

  onTabChange(event: any) {
    const status = this.statusTabs.find(x => x.tab === event).status;
    const queryParams = {
        ...this.#activatedRoute.snapshot.queryParams
    };
    delete queryParams.userProgressStatus;

    this.#router.navigate(['admin/people'], {
      queryParams: {
        userProgressStatus: status, ...queryParams
      }
    });
  }


  ngOnInit() {
    const currenStage = this.#activatedRoute.snapshot.queryParams['userProgressStatus'] ?
      this.#activatedRoute.snapshot.queryParams['userProgressStatus'] :
      this.#activatedRoute.snapshot.data['userProgressStatus']
    this.selectedIndex.set(this.statusTabs.find(x => x.status == currenStage).tab);

    this.buildFilterForm();
    this.subscribeToFilter();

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

        let formValue = Object.assign(queryParams, new CustomerResponse());

        if (this.checkQueryParams(formValue)) {
          this.filterDrawerOpened.set(true);
        }
        if (this.checkFilterForm()) {
          const addressFields = ['republicId', 'provinceId', 'communityId', 'streetAndNumber'];

          // Extract address-related fields
          const address = {} as any;
          const rest = { ...queryParams };

          for (const key of addressFields) {
            if (key in queryParams) {
              address[key] = queryParams[key];
              delete rest[key];
            }
          }
          this.filterForm.patchValue({
            ...rest,
            address: address
          }, {emitEvent: false});
        //  this.filterForm.patchValue(formValue, {emitEvent: false});
        }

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

  checkFilterForm(): boolean {
    return Object.keys(this.filterForm.controls).some(key => {
      const control = this.filterForm.get(key);
      return control?.value !== null && control?.value !== '';
    });
  }

  subscribeToFilter() {
    this.filterForm.valueChanges.pipe(
      debounceTime(500),
      takeUntil(this._onDestroy),
      tap(value => {
        this.isLoading = true;
        const queryParams = {
          ...value,
          ...value.address,
          //  ...this.#activatedRoute.snapshot.queryParams
        };
        delete queryParams.address; // optional: remove nested object
        this.#router.navigate([], {
          relativeTo: this.#activatedRoute,
          queryParams: queryParams,
          queryParamsHandling: 'merge'

        });
        this.isLoading = false;
      })
    ).subscribe()
  }

  moveToNextStage(id: string) {

  }

  viewDetails(id: string) {
    this.#router.navigate([id], {relativeTo: this.#activatedRoute});
  }

  translateData(personId: string) {
    const dialogRef = this.#dialog.open(TranslateDataComponent, {
      data: {
        personId: personId,
      },
      minWidth: "80vw"
    });
    dialogRef.afterClosed().pipe(
      takeUntil(this._onDestroy),
      filter(res => !!res),
      concatMap(_ => {
        this.#router.navigated = false;
        return this.#router.navigate([], {queryParams: this.#activatedRoute.snapshot.queryParams});
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }

  buildFilterForm() {
    this.filterForm = new FormGroup({
      firstname: new FormControl(),
      lastname: new FormControl(),
      middlename: new FormControl(),
      email: new FormControl(),
      phoneNumber: new FormControl(),
      socialCard: new FormControl(),
      identityDocumentType: new FormControl(),
      identityDocumentNumber: new FormControl(),
      birthdateStart: new FormControl(),
      birthdateEnd: new FormControl(),
      address: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
        streetAndNumber: new FormControl()
      }),
    })
  }

  get address(): FormGroup {
    return this.filterForm.get('address') as FormGroup;
  }


  clearFilters() {
    this.filterForm.reset();
  }

  export() {
  }

  disablePerson(data: any) {
    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(Messages.DISABLE_EMPLOYEE, {name: data.fullName});

    dialogRef.afterClosed().pipe(
      takeUntil(this._onDestroy),
      filter(res => !!res),
      concatMap(x => this.#user.disable(data.userId)),
      concatMap(_ => {
        this.#router.navigated = false;
        return this.#router.navigate([], {queryParams: this.#activatedRoute.snapshot.queryParams});
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }

  restorePerson(data: any) {
    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(Messages.RESTORE_EMPLOYEE, {name: data.fullName});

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

  protected readonly UserProgressStatus = UserProgressStatus;
  protected readonly IdentityDocumentType = IdentityDocumentType;
}
