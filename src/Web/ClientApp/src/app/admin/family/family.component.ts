import {Component, DestroyRef, inject, OnInit, signal, ViewChild} from '@angular/core';
import {ActivatedRoute, Router, RouterLink} from "@angular/router";
import {MatTableDataSource, MatTableModule} from "@angular/material/table";
import {
  FamilyHeadResponse, IdentityDocumentType, OrganizationType,
  PaginatedListOfFamilyHeadResponse, VerificationStatus
} from "../../web-api-client";
import {MatPaginator, PageEvent} from "@angular/material/paginator";
import {FormControl, FormGroup, FormsModule, ReactiveFormsModule} from "@angular/forms";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {debounceTime, distinctUntilChanged, finalize} from "rxjs";
import {GetFamilyHeadsQuery} from "./family.service";
import {AddressFormComponent} from "../../shared/address-form/address-form.component";
import {MatButton, MatIconButton} from "@angular/material/button";
import {MatDrawer, MatDrawerContainer} from "@angular/material/sidenav";
import {MatFormField, MatLabel, MatSuffix} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {MatTab, MatTabGroup, MatTabLabel} from "@angular/material/tabs";
import {DatePipe, NgForOf, NgIf, NgTemplateOutlet} from "@angular/common";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {TranslatePipe} from "@ngx-translate/core";
import {MatTooltip} from "@angular/material/tooltip";
import {
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
  MatEndDate,
  MatStartDate
} from "@angular/material/datepicker";
import {VerificationStatusComponent} from "../../shared/verification-status/verification-status.component";

@Component({
  selector: 'app-family',
  standalone: true,
  imports: [MatTableModule, AddressFormComponent, FormsModule, MatButton, MatDrawer, MatDrawerContainer, MatFormField,
    MatIcon, MatIconButton, MatInput, MatLabel, MatOption, MatSelect, MatSuffix, MatTab, MatTabGroup, MatTabLabel, NgIf,
    NgTemplateOutlet, NgxIntlTelInputModule, ReactiveFormsModule, TranslatePipe, MatPaginator, MatTooltip, MatDateRangeInput, MatDateRangePicker, MatDatepickerToggle, MatEndDate, MatStartDate, NgForOf, RouterLink, DatePipe, VerificationStatusComponent],
  templateUrl: './family.component.html',
  styleUrl: './family.component.css'
})
export class FamilyComponent implements OnInit{
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  filterDrawerOpened = signal<boolean>(false);
  protected readonly identityDocumentType = IdentityDocumentType;
  identityDocumentTypes = Object.keys(IdentityDocumentType).filter(key => !isNaN(Number(key)));
  displayedColumns = ['fullName', 'socialCard', 'identityDocumentNumber', 'birthdate', 'registrationAddress',
    'phoneNumber', 'email', 'verificationStatus', 'familyMembersCount', 'actions'];
  dataSource = new MatTableDataSource<FamilyHeadResponse>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  verificationStatuses = Object.keys(VerificationStatus).filter(key => !isNaN(Number(key)));
  filterForm: FormGroup;
  isLoading = false;
  length = 100;
  pageSize = 5;
  pageIndex = 0;

  ngOnInit() {
    this.buildFilterForm();
    this.subscribeToFilter();
    this.activatedRoute.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((data: any) => data.paginatedList as PaginatedListOfFamilyHeadResponse),
      tap(data=>{
        this.isLoading = true;
        const queryParams = Object.assign(
          new GetFamilyHeadsQuery(),
          this.activatedRoute.snapshot.queryParams
        );
        this.patchQueryParams(queryParams)

        if (!this.dataSource) {
          this.dataSource = new MatTableDataSource<FamilyHeadResponse>(data.items);
        } else {
          this.dataSource.data = data.items;
        }

        this.pageIndex = data.pageNumber - 1;
        this.length = data.totalCount;
        this.isLoading = false;
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }

  buildFilterForm(){
    this.filterForm = new FormGroup({
      firstname: new FormControl(),
      lastname: new FormControl(),
      middleName: new FormControl(),
      phoneNumber: new FormControl(),
      email: new FormControl(),
      socialCard: new FormControl(),
      identityDocumentType: new FormControl(),
      identityDocumentNumber: new FormControl(),
      birthdateStart: new FormControl(),
      birthdateEnd: new FormControl(),
      verificationStatus: new FormControl(),
      minFamilyMembersCount: new FormControl(),
      maxFamilyMembersCount: new FormControl(),
      address: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
        streetAndNumber: new FormControl()
      }),
    })
  }

  subscribeToFilter(){
    this.filterForm.valueChanges.pipe(
      takeUntilDestroyed(this.destroyRef),
      debounceTime(800),
      distinctUntilChanged(),
      tap(value=>{
        const { address, ...rest } = value;

        const queryParams = {
          ...rest,
          ...address // flatten address fields
        };

        this.router.navigate([], {
          relativeTo: this.activatedRoute,
          queryParams: queryParams
        })
      }),
      finalize(() => this.isLoading = false)
    ).subscribe()
  }

  clearFilters() {
    this.filterForm.reset();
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
    this.isLoading = false;
  }

  checkQueryParams(query: GetFamilyHeadsQuery){
    return !!query.firstname || !!query.lastname || !!query.middleName || !!query.phoneNumber || !!query.birthdateEnd
      || !!query.socialCard || !!query.identityDocumentNumber || !!query.identityDocumentType || !!query.birthdateStart
      || !!query.email || !!query.verificationStatus || !!query.minFamilyMembersCount || !!query.maxFamilyMembersCount;
  }

  patchQueryParams(queryParams){
    if(!!this.checkQueryParams(queryParams)){
      const { republicId, provinceId, communityId, streetAndNumber, ...rest } = queryParams;
      this.filterForm.patchValue({
        ...rest,
        address: { republicId, provinceId, communityId, streetAndNumber }
      }, {emitEvent: false});
      this.filterDrawerOpened.set(true);

      if(queryParams.birthdateStart) {
        this.filterForm.get('birthdateStart').patchValue(new Date(queryParams.birthdateStart), {emitEvent: false})
      }

      if(queryParams.birthdateEnd) {
        this.filterForm.get('birthdateEnd').patchValue(new Date(queryParams.birthdateEnd), {emitEvent: false})
      }
    }

    this.pageSize = queryParams['pageSize'] || 5;
  }

  get address(){
    return this.filterForm.get('address') as FormGroup;
  }

  focusField(event: Event) {
    event.stopPropagation();
  }

  protected readonly organizationType = OrganizationType;
  protected readonly VerificationStatus = VerificationStatus;
}
