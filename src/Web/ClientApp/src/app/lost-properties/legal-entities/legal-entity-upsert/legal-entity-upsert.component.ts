import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { AddressFormComponent } from '../../../shared/address-form/address-form.component';
import { MatButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import {
  MatDatepicker,
  MatDatepickerInput,
  MatDatepickerToggle,
} from '@angular/material/datepicker';
import { MatError, MatFormField, MatHint, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatOption } from '@angular/material/autocomplete';
import { MatSelect } from '@angular/material/select';
import { NgForOf, NgIf } from '@angular/common';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import {
  CoOwnerResponse,
  CoOwnerWithPercentage,
  CreateBuildingCommand,
  CreateLegalPersonCommand,
  OrganizationType,
  RepublicFilter,
  UpdateBuildingCommand,
  UpdateLegalPersonCommand,
  UpsertAddressCommand,
} from '../../../web-api-client';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, map, switchMap, tap } from 'rxjs/operators';
import { filter, finalize, Observable, throwError } from 'rxjs';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { LostPropertiesService } from '../../lost-properties.service';
import { CoOwnerDialogComponent } from '../../co-owner-dialog/co-owner-dialog.component';
import { CoOwnerComponent } from '../../co-owner/co-owner.component';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { LoaderComponent } from '../../../shared/loader/loader.component';
import { ServerErrorHandlerService } from '../../../core/services/server-error-handler.service';
import { MatTooltip } from '@angular/material/tooltip';
import { BreadcrumbService } from '../../../shared/breadcrumb/breadcrumb.service';

@Component({
  selector: 'app-legal-entity-upsert',
  standalone: true,
  imports: [
    AddressFormComponent,
    MatButton,
    MatCheckbox,
    MatDatepicker,
    MatDatepickerInput,
    MatDatepickerToggle,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatOption,
    MatSelect,
    MatSuffix,
    NgForOf,
    NgIf,
    ReactiveFormsModule,
    TranslatePipe,
    MatHint,
    CoOwnerComponent,
    MatProgressSpinner,
    MatError,
    LoaderComponent,
    MatTooltip,
  ],
  templateUrl: './legal-entity-upsert.component.html',
  styleUrl: './legal-entity-upsert.component.css',
})
export class LegalEntityUpsertComponent implements OnInit {
  readonly dialog = inject(MatDialog);
  readonly destroyRef = inject(DestroyRef);
  readonly route = inject(ActivatedRoute);
  readonly lostPropertiesService = inject(LostPropertiesService);
  private router = inject(Router);
  private serverErrorHandler = inject(ServerErrorHandlerService);
  private breadcrumb = inject(BreadcrumbService);
  private translate = inject(TranslateService);
  coOwners = signal<CoOwnerResponse[]>([]);
  isLoading = signal(false);
  organizationTypeEnum = OrganizationType;
  organizationTypes = Object.keys(OrganizationType).filter((key) => !isNaN(Number(key)));
  protected readonly OrganizationType = OrganizationType;
  formGroup: FormGroup;
  id: string;
  ownerPersonId?: string;

  ngOnInit(): void {
    this.buildForm();
    this.subscribeToPercentageChanges();
    this.ownerPersonId = this.route.snapshot.queryParamMap.get('ownerPersonId');
    this.id = this.route.snapshot.paramMap.get('id');

    if (this.id) this.getLegalEntity();

    this.translate.onLangChange
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => {
          if (this.id) this.getLegalEntity();
        }),
      )
      .subscribe();
  }

  getLegalEntity() {
    this.isLoading.set(true);
    this.lostPropertiesService
      .getLegalEntityById(this.id)
      .pipe(
        tap((res) => {
          this.id = res.id;
          this.formGroup.patchValue(res);
          this.address.patchValue(res.address);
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
      name: new FormControl('', Validators.required),
      taxNumber: new FormControl(null, Validators.pattern(/^$|^.{8}$/)),
      organizationType: new FormControl(null, Validators.required),
      registrationNumber: new FormControl(null),
      registrationDate: new FormControl(null),
      lastYearTurnover: new FormControl(null, Validators.required),
      ownershipPercentage: new FormControl(null, Validators.required),
      hasCertificateFiles: new FormControl(false, Validators.required),
      hasRegistryExtractFiles: new FormControl(false, Validators.required),
      assetsValue: new FormControl(null, Validators.required),
      businessEstimatedValue: new FormControl(null),
      coOwners: new FormControl(),
      address: new FormGroup({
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
    if (formValue.taxNumber === '') formValue.taxNumber = null;
    if (formValue.registrationNumber === '') formValue.registrationNumber = null;

    const command = this.id
      ? Object.assign(new UpdateLegalPersonCommand(), this.formGroup.value, {
          id: this.id,
          address: Object.assign(new UpsertAddressCommand(), this.formGroup.get('address').value),
        })
      : Object.assign(new CreateLegalPersonCommand(), this.formGroup.value, {
          address: Object.assign(new UpsertAddressCommand(), this.formGroup.get('address').value),
        });

    command.coOwners = this.coOwners().map((x) => {
      let coOwner = new CoOwnerWithPercentage();
      coOwner.coOwnerId = x.id;
      coOwner.ownershipPercentage = x.ownershipPercentage;
      return coOwner;
    });

    command.ownerPersonId = this.ownerPersonId ?? null;

    const request$ = this.id
      ? (this.lostPropertiesService.updateLegalEntity(command) as Observable<any>)
      : (this.lostPropertiesService.createLegalEntity(command) as Observable<any>);

    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          this.router.navigate([this.id ? '../../' : '../'], { relativeTo: this.route });
        }),
        finalize(() => this.isLoading.set(false)),
        catchError((res) => {
          this.serverErrorHandler.handleServerError(res, this.formGroup);
          return throwError(() => res);
        }),
      )
      .subscribe();
  }

  get address(): FormGroup {
    return this.formGroup.get('address') as FormGroup;
  }

  addCoOwner() {
    this.dialog
      .open(CoOwnerDialogComponent, {
        autoFocus: false,
        minWidth: '80vw',
        disableClose: true,
        data: { isLegal: true, coOwners: this.coOwners(), personId: this.ownerPersonId },
      })
      .afterClosed()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        filter((res) => !!res),
        tap((res) => {
          this.coOwners.set([...this.coOwners(), res]);
          console.log(this.coOwners());
        }),
      )
      .subscribe();
  }

  deleteCoOwner(idToRemove: string) {
    this.coOwners.set(this.coOwners().filter((x) => x.id !== idToRemove));
    this.formGroup.get('coOwners').clearValidators();
    this.formGroup.get('coOwners').updateValueAndValidity();
  }

  protected readonly RepublicFilter = RepublicFilter;

  subscribeToPercentageChanges() {
    this.formGroup
      .get('ownershipPercentage')
      .valueChanges.pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          this.formGroup.get('coOwners').clearValidators();
          this.formGroup.get('coOwners').updateValueAndValidity();
        }),
      )
      .subscribe();
  }

  percentageChanged() {
    this.formGroup.get('coOwners').clearValidators();
    this.formGroup.get('coOwners').updateValueAndValidity();
  }
}
