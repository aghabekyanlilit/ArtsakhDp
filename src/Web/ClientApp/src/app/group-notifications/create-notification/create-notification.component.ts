import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  OnDestroy,
  OnInit,
  signal,
  ViewChild
} from '@angular/core';
import {MatDrawer, MatDrawerContainer} from "@angular/material/sidenav";
import {MatStep, MatStepLabel, MatStepper} from "@angular/material/stepper";
import {MatFormFieldModule, MatLabel} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {FormControl, FormGroup, ReactiveFormsModule} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {MatDatepickerModule} from "@angular/material/datepicker";
import {provideNativeDateAdapter} from "@angular/material/core";
import {MatSelectModule} from "@angular/material/select";
import {DatePipe} from "@angular/common";
import {MatTableDataSource, MatTableModule} from "@angular/material/table";
import {MatIcon} from "@angular/material/icon";
import {MatButton, MatIconButton} from "@angular/material/button";
import {Editor, NgxEditorModule, toHTML} from 'ngx-editor';
import {GetReceiversQuery, GroupNotificationsService} from "../group-notifications.service";
import {finalize, from} from "rxjs";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {
  CreateTechnicalNotificationRequest, Gender, PaginatedListOfPersonForNotificationResponse,
  PersonForNotificationResponse, UserProgressStatus
} from "../../web-api-client";
import {AddressFormComponent} from "../../shared/address-form/address-form.component";
import {MatPaginator, PageEvent} from "@angular/material/paginator";
import {ActivatedRoute, Router} from "@angular/router";

@Component({
  selector: 'app-create-notification',
  standalone: true,
  imports: [
    MatDrawer,
    MatDrawerContainer,
    MatStepper,
    MatStep,
    MatStepLabel,
    MatInput,
    MatLabel,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatFormFieldModule, MatDatepickerModule, MatSelectModule, DatePipe, MatTableModule, MatIcon, MatIconButton, MatButton,
    NgxEditorModule, AddressFormComponent, MatPaginator
  ],
  templateUrl: './create-notification.component.html',
  styleUrl: './create-notification.component.css',
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class CreateNotificationComponent implements OnInit, OnDestroy{
  readonly groupNotificationsService = inject(GroupNotificationsService);
  readonly destroyRef = inject(DestroyRef);
  readonly activatedRoute = inject(ActivatedRoute);
  readonly router = inject(Router);
  public firstForm: FormGroup;
  public secondForm: FormGroup;
  dataSource = new MatTableDataSource<PersonForNotificationResponse>([]);
  filterDrawerOpened = signal<boolean>(false);
  displayedColumns: string[] = ['fullname', 'ssn', 'identityDocumentNumber', 'birthdate', 'registrationAddress',
    'phone', 'email', 'isPreverified'];
  editor: Editor;
  progressStatusEnum = UserProgressStatus;
  @ViewChild(MatPaginator) paginator: MatPaginator;
  isLoading = false;
  length = 100; // total number of items
  pageSize = 5; // items per page
  pageIndex = 0;

  ngOnInit() {
    this.buildFirstForm();
    this.buildSecondForm();
    this.isLoading = true;
    this.activatedRoute.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((data: any) => data.paginatedList as PaginatedListOfPersonForNotificationResponse),
      tap(data=>{
        if (!this.dataSource) {
          this.dataSource = new MatTableDataSource<PersonForNotificationResponse>(data.items);
        } else {
          this.dataSource.data = data.items;
        }

        const queryParams = this.activatedRoute.snapshot.queryParams;


        this.pageSize = queryParams['pageSize'] || 5;
        this.pageIndex = data.pageNumber - 1;
        this.length = data.totalCount;
        this.isLoading = false;
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }

  buildFirstForm(){
    this.firstForm = new FormGroup({
      birthDateRange: new FormGroup({
        start: new FormControl(),
        end: new FormControl(),
      }),
      gender: new FormControl(),
      status: new FormControl(),
      registrationAddress: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
      }),
      residentialAddress: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
      }),
      birthAddress: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
      }),
    })
  }

  get residentialAddress(){
    return this.firstForm.get('residentialAddress') as FormGroup;
  }

  get birthAddress(){
    return this.firstForm.get('birthAddress') as FormGroup;
  }

  get registrationAddress(){
    return this.firstForm.get('registrationAddress') as FormGroup;
  }

  get birthDateRange(){
    return this.firstForm.get('birthDateRange') as FormGroup;
  }

  buildSecondForm(){
    this.editor = new Editor();
    this.secondForm = new FormGroup({
      title: new FormControl(),
      description: new FormControl(),
    })
  }

  submit(){
    let command = Object.assign(this.secondForm.value, new CreateTechnicalNotificationRequest());
    command.description = toHTML(this.secondForm.get('description').value)
    this.groupNotificationsService.createNotification(command).pipe(
      takeUntilDestroyed(this.destroyRef),
    ).subscribe()
  }

  findReceivers(){
    let query: GetReceiversQuery = Object.assign(this.firstForm.value, new GetReceiversQuery());
    query.birthdateStart = this.birthDateRange.get('start')?.value;
    query.birthdateEnd = this.birthDateRange.get('end')?.value;
    query.registrationAddressRepublicId = this.registrationAddress.get('republicId')?.value;
    query.registrationAddressProvinceId = this.registrationAddress.get('provinceId')?.value;
    query.registrationAddressCommunityId = this.registrationAddress.get('communityId')?.value;
    query.residentialAddressRepublicId = this.residentialAddress.get('republicId')?.value;
    query.residentialAddressProvinceId = this.residentialAddress.get('provinceId')?.value;
    query.residentialAddressCommunityId = this.residentialAddress.get('communityId')?.value;
    query.birthplaceRepublicId = this.birthAddress.get('republicId')?.value;
    query.birthplaceProvinceId = this.birthAddress.get('provinceId')?.value;
    query.birthplaceCommunityId = this.birthAddress.get('communityId')?.value;

    this.router.navigate([], {
      relativeTo: this.activatedRoute,
      queryParams: query
    })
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
      queryParamsHandling: 'merge' // merge with existing query params
    });
    this.isLoading = false;
  }

  ngOnDestroy(): void {
    this.editor.destroy();
  }

  protected readonly Gender = Gender;
}
