import {Component, DestroyRef, inject, OnInit, signal, ViewChild} from '@angular/core';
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
import {DatePipe, NgClass, NgForOf, NgIf, NgTemplateOutlet} from "@angular/common";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {ActivatedRoute, Router, RouterLink} from "@angular/router";
import {MatDialog} from "@angular/material/dialog";
import {concatMap, debounceTime, filter, finalize} from "rxjs";
import {IdentityDocumentType, Language, PersonResponse, VerificationStatus} from "../../web-api-client";
import {Role} from "../../core/enums/role.enum";
import {MatTooltipModule} from "@angular/material/tooltip";
import {map, tap} from "rxjs/operators";
import {DisableUserCommand, InformationType} from "../../auth-api-client";
import {AddressFormComponent} from "../../shared/address-form/address-form.component";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {MatDatepicker, MatDatepickerInput, MatDatepickerToggle} from "@angular/material/datepicker";
import {TranslateDataComponent} from "./translate-data/translate-data.component";
import {Messages} from "../../core/constants/messages";
import {UserService} from "../user/user.service";
import {DisableUserDialogComponent} from "../user/disable-user-dialog/disable-user-dialog.component";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {getActionType} from "../lost-properties/change-status/getActionType";
import {HasPermissionDirective} from "../../core/directives/permissions/has-permission.directive";
import {ChangeStatusComponent} from "../lost-properties/change-status/change-status.component";
import {VerificationStatusComponent} from "../../shared/verification-status/verification-status.component";
import {CustomersResponse} from "../../resolvers/people/people.resolver";

export interface StatusTab {
  tab: number,
  status: VerificationStatus,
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
    MatDatepickerToggle,
    RouterLink,
    HasPermissionDirective,
    NgIf,
    NgClass,
    VerificationStatusComponent,
    NgForOf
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
  private dialog = inject(MatDialog);
  private destroyRef = inject(DestroyRef);
  isLoading = false;
  columnDefinitions = [
    {def: "fullname", visible: true},
    {def: "socialCard", visible: true},
    {def: "identityDocumentNumber", visible: true},
    {def: "birthdate", visible: true},
    {def: "registrationAddress", visible: true},
    {def: "email", visible: true},
    {def: "isPreverified", visible: true},
    {def: "hasAccount", visible: true},
    {def: "verificationStatus", visible: false},
    {def: "actions", visible: true}
  ];

  getDisplayedColumns(): string[] {
    return this.columnDefinitions.filter(cd => cd.visible).map(cd => cd.def);
  }

  dataSource = new MatTableDataSource<PersonResponse>([]);
  selectedIndex = signal<number>(0);
  filterDrawerOpened = signal<boolean>(false);
  languages = Object.keys(Language).filter(key => !isNaN(Number(key)));

  roles = Object.values(Role);
  statusTabs: StatusTab[] = [
    { tab: 0, status: null, icon: 'all_inbox' },
    { tab: 1, status: VerificationStatus.None, icon: 'hourglass_empty' },
    { tab: 2, status: VerificationStatus.Pending, icon: 'inbox' },
    { tab: 3, status: VerificationStatus.InProgress, icon: 'autorenew' },
    { tab: 4, status: VerificationStatus.UnderReview, icon: 'rule' },
    { tab: 5, status: VerificationStatus.Approved, icon: 'task_alt' },
    { tab: 6, status: VerificationStatus.Rejected, icon: 'highlight_off' }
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
    delete queryParams.status;

    this.#router.navigate(['admin/people'], {
      queryParams: {
        status: status, ...queryParams
      }
    });
  }


  ngOnInit() {
    this.buildFilterForm();
    this.subscribeToFilter();

    this.#activatedRoute.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((data: any) => data.paginatedList),
      tap(data => {
        const queryParams = this.#activatedRoute.snapshot.queryParams;
        this.patchQueryParams(queryParams);

        if (!this.dataSource) {
          this.dataSource = new MatTableDataSource<any>(data.items);
        } else {
          this.dataSource.data = data.items;
        }

        this.pageIndex = data.pageNumber - 1;
        this.length = data.totalCount;
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();

  }

  checkQueryParams(query: any) {
    return !!query.firstName || !!query.lastName || !!query.middleName || !!query.email || !!query.phoneNumber
      || !!query.socialCard || !!query.identityDocumentType || !!query.identityDocumentNumber || !!query.auth
      || !!query.birthdateStart || !!query.birthdateEnd || !!query.republicId || !!query.provinceId
      || !!query.communityId || !!query.streetAndNumber || !!query.language || !!query.showBaseOnly;
  }

  subscribeToFilter() {
    this.filterForm.valueChanges.pipe(
      debounceTime(500),
      takeUntilDestroyed(this.destroyRef),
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

  viewDetails(id: string) {
    this.#router.navigate([id], {relativeTo: this.#activatedRoute});
  }

  viewLostProperty(personId: string) {
    this.#router.navigate([`${personId}/lost-properties`], {relativeTo: this.#activatedRoute});
  }

  translateData(personId: string) {
    const dialogRef = this.#dialog.open(TranslateDataComponent, {
      data: {
        personId: personId,
      },
      minWidth: "80vw"
    });
    dialogRef.afterClosed().pipe(
      takeUntilDestroyed(this.destroyRef),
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
      firstName: new FormControl(),
      lastName: new FormControl(),
      middleName: new FormControl(),
      email: new FormControl(),
      phoneNumber: new FormControl(),
      socialCard: new FormControl(),
      identityDocumentType: new FormControl(),
      identityDocumentNumber: new FormControl(),
      birthdateStart: new FormControl(),
      birthdateEnd: new FormControl(),
      language: new FormControl(),
      auth: new FormControl(),
      showBaseOnly: new FormControl(),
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
    const dialogRef = this.#dialog.open(DisableUserDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(Messages.DISABLE_PERSON, {name: data.fullName});

    dialogRef.afterClosed().pipe(
      takeUntilDestroyed(this.destroyRef),
      filter(res => !!res),
      concatMap((x) => {
        const command = new DisableUserCommand({
          userId: data.userId,
          reason: x.reason
        });
        return this.#user.disable(command);
      }),
      concatMap(_ => {
        this.#router.navigated = false;
        return this.#router.navigate([], {queryParams: this.#activatedRoute.snapshot.queryParams});
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }

  openStatusHistory(personId: string) {
    this.#router.navigate([`status-history/${personId}`], {relativeTo: this.#activatedRoute});
  }

  moveAhead(person: PersonResponse){
    this.changeStatus(person, 'ahead')
  }

  moveBack(person: PersonResponse){
    this.changeStatus(person, 'back')
  }

  reject(person: PersonResponse){
    this.changeStatus(person, 'reject')
  }

  changeStatus(person: PersonResponse, direction: 'ahead' | 'back' | 'reject'){
    const dialogRef = this.dialog.open(ChangeStatusComponent, {
      data: {
        entityId: person.personId,
        informationType: InformationType.Person,
        direction: direction,
        title: 'changeStatus.' + direction + ".person",
        currentStatus: person.status,
        titleValue: person.fullName
      },
      width: '30%'
    });

    dialogRef.afterClosed().pipe(
      takeUntilDestroyed(this.destroyRef),
      filter(res => !!res),
      concatMap(_ => {
        this.#router.navigated = false;
        return this.#router.navigate([], {queryParams: this.#activatedRoute.snapshot.queryParams});
      })
    ).subscribe();
  }

  patchQueryParams(queryParams){
    let selectedTab = !!queryParams.status
      ? this.statusTabs.find(x => x.status == queryParams.status).tab : 0;
    this.selectedIndex.set(selectedTab);
    this.columnDefinitions.find(c => c.def == 'verificationStatus').visible = this.selectedIndex() == 0;

    if(!!this.checkQueryParams(queryParams)){
      const { republicId, provinceId, communityId, streetAndNumber, ...rest } = queryParams;
      this.filterForm.patchValue({
        ...rest,
        address: { republicId, provinceId, communityId, streetAndNumber }
      }, {emitEvent: false});

      this.filterForm.get('showBaseOnly')
        .patchValue(queryParams.showBaseOnly ? queryParams.showBaseOnly == 'true' : null, {emitEvent: false});

      this.filterForm.get('auth')
        .patchValue(queryParams.auth ? queryParams.auth == 'true' : null, {emitEvent: false});
      this.filterDrawerOpened.set(true);
    }

    this.pageSize = queryParams['pageSize'] || 5;
  }

  protected readonly VerificationStatus = VerificationStatus;
  protected readonly IdentityDocumentType = IdentityDocumentType;
  protected readonly getActionType = getActionType;
  protected readonly InformationType = InformationType;
  protected readonly Language = Language;
}
