import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { NgIf, Location } from '@angular/common';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { AddressFormComponent } from '../../../shared/address-form/address-form.component';
import { MatSelectModule } from '@angular/material/select';
import {
  BuildingType,
  CoOwnerResponse,
  CreateBuildingCommand,
  RepublicFilter,
  UpdateBuildingCommand,
  UpsertAddressCommand,
  VerificationStatus,
} from '../../../web-api-client';
import { MatButtonModule } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatDialog } from '@angular/material/dialog';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CoOwnerDialogComponent } from '../../co-owner-dialog/co-owner-dialog.component';
import { LostPropertiesService } from '../../lost-properties.service';
import { catchError, tap } from 'rxjs/operators';
import { CoOwnerComponent } from '../../co-owner/co-owner.component';
import { filter, finalize, Observable, throwError } from 'rxjs';
import { ActivatedRoute, Router } from '@angular/router';
import { LoaderComponent } from '../../../shared/loader/loader.component';
import { ServerErrorHandlerService } from '../../../core/services/server-error-handler.service';
import { MatTooltip } from '@angular/material/tooltip';
import { BreadcrumbService } from '../../../shared/breadcrumb/breadcrumb.service';

@Component({
  selector: 'app-building-upsert',
  standalone: true,
  imports: [
    MatFormFieldModule,
    MatInputModule,
    NgIf,
    ReactiveFormsModule,
    TranslatePipe,
    AddressFormComponent,
    MatSelectModule,
    MatButtonModule,
    MatIcon,
    MatCheckbox,
    CoOwnerComponent,
    LoaderComponent,
    MatTooltip,
  ],
  templateUrl: './building-upsert.component.html',
  styleUrl: './building-upsert.component.css',
})
export class BuildingUpsertComponent implements OnInit {
  readonly dialog = inject(MatDialog);
  private destroyRef = inject(DestroyRef);
  private route = inject(ActivatedRoute);
  private lostPropertiesService = inject(LostPropertiesService);
  private router = inject(Router);
  private location = inject(Location);
  private serverErrorHandler = inject(ServerErrorHandlerService);
  private breadcrumb = inject(BreadcrumbService);
  private translate = inject(TranslateService);

  formGroup: FormGroup;
  protected readonly BuildingType = BuildingType;
  coOwners = signal<CoOwnerResponse[]>([]);
  isLoading = signal(false);
  id: string;
  personId: string;

  legalPersonId?: string;
  ownerPersonId?: string;

  ngOnInit(): void {
    this.buildForm();

    this.legalPersonId = this.route.snapshot.queryParamMap.get('legalPersonId');
    this.ownerPersonId = this.route.snapshot.queryParamMap.get('ownerPersonId');
    this.id = this.route.snapshot.paramMap.get('id');
    this.personId = this.route.snapshot.queryParamMap.get('personId');

    if (this.id) this.getBuilding();

    this.translate.onLangChange
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => {
          if (this.id) this.getBuilding();
        }),
      )
      .subscribe();
  }

  getBuilding() {
    this.isLoading.set(true);
    this.lostPropertiesService
      .getBuildingById(this.id)
      .pipe(
        tap((res) => {
          this.id = res.id;
          this.formGroup.patchValue(res);
          this.registrationAddress.patchValue(res.address);
          this.coOwners.set(res.coOwners);
          this.breadcrumb.setPersonName(res.code);
          this.isLoading.set(false);
        }),
        catchError((res) => {
          this.isLoading.set(false);
          return throwError(() => res.errors);
        }),
      )
      .subscribe();
  }

  buildForm(): any {
    this.formGroup = new FormGroup({
      buildingType: new FormControl('', Validators.required),
      certificateNumber: new FormControl(null, [Validators.maxLength(50)]),
      area: new FormControl(null, [Validators.required, Validators.min(1)]),
      hasCertificateFiles: new FormControl(false, Validators.required),
      coOwnerIds: new FormArray([]),
      registrationAddress: new FormGroup({
        id: new FormControl(),
        republicId: new FormControl('', Validators.required),
        provinceId: new FormControl('', Validators.required),
        communityId: new FormControl('', Validators.required),
        streetAndNumber: new FormControl('', [
          Validators.required,
          Validators.pattern(/^(?!\s+$).+/),
        ]),
      }),
    });
  }

  onSubmit() {
    this.formGroup.markAllAsTouched();
    if (this.formGroup.invalid) return;

    this.isLoading.set(true);

    const formValue = { ...this.formGroup.value };
    if (formValue.certificateNumber === '') formValue.certificateNumber = null;

    const command = this.id
      ? Object.assign(new UpdateBuildingCommand(), formValue, {
          id: this.id,
          coOwnerIds: this.coOwners().map((x) => x.id),
          registrationAddress: Object.assign(
            new UpsertAddressCommand(),
            this.formGroup.get('registrationAddress').value,
          ),
        })
      : Object.assign(new CreateBuildingCommand(), formValue, {
          coOwnerIds: this.coOwners().map((x) => x.id),
          registrationAddress: Object.assign(
            new UpsertAddressCommand(),
            this.formGroup.get('registrationAddress').value,
          ),
          legalPersonId: this.legalPersonId,
        });

    command.ownerPersonId = this.ownerPersonId ?? null;

    const request$ = this.id
      ? (this.lostPropertiesService.updateBuilding(command) as Observable<any>)
      : (this.lostPropertiesService.createBuilding(command) as Observable<any>);

    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.location.back()),
        finalize(() => this.isLoading.set(false)),
        catchError((res) => {
          this.serverErrorHandler.handleServerError(res, this.formGroup);
          return throwError(() => res.errors);
        }),
      )
      .subscribe();
  }

  addCoOwner() {
    this.dialog
      .open(CoOwnerDialogComponent, {
        autoFocus: false,
        minWidth: '80vw',
        disableClose: true,
        data: { coOwners: this.coOwners(), personId: this.personId },
      })
      .afterClosed()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        filter((res) => !!res),
        tap((res) => {
          this.coOwners.set([...this.coOwners(), res]);
        }),
      )
      .subscribe();
  }

  deleteCoOwner(idToRemove: string) {
    this.coOwners.set(this.coOwners().filter((x) => x.id !== idToRemove));
  }

  get registrationAddress(): FormGroup {
    return this.formGroup.get('registrationAddress') as FormGroup;
  }

  protected readonly RepublicFilter = RepublicFilter;
  protected readonly VerificationStatus = VerificationStatus;
}
