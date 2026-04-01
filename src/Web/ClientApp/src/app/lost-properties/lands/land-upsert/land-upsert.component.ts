import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { AddressFormComponent } from '../../../shared/address-form/address-form.component';
import { MatButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatError, MatFormField, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatOption } from '@angular/material/autocomplete';
import { MatSelect } from '@angular/material/select';
import { NgForOf, NgIf, Location } from '@angular/common';
import {
  FormArray,
  FormBuilder,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import {
  CoOwnerResponse,
  CreateLandCommand,
  LandType,
  RepublicFilter,
  UpdateLandCommand,
  UpsertAddressCommand,
} from '../../../web-api-client';
import { CoOwnerComponent } from '../../co-owner/co-owner.component';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { LostPropertiesService } from '../../lost-properties.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, map, switchMap, tap } from 'rxjs/operators';
import { concatMap, filter, finalize, Observable, throwError } from 'rxjs';
import { CoOwnerDialogComponent } from '../../co-owner-dialog/co-owner-dialog.component';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { LoaderComponent } from '../../../shared/loader/loader.component';
import { ServerErrorHandlerService } from '../../../core/services/server-error-handler.service';
import { MatTooltip } from '@angular/material/tooltip';
import { BreadcrumbService } from '../../../shared/breadcrumb/breadcrumb.service';

@Component({
  selector: 'app-land-upsert',
  standalone: true,
  imports: [
    AddressFormComponent,
    MatButton,
    MatCheckbox,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatOption,
    MatSelect,
    NgForOf,
    NgIf,
    ReactiveFormsModule,
    TranslatePipe,
    CoOwnerComponent,
    MatProgressSpinner,
    MatError,
    LoaderComponent,
    MatTooltip,
  ],
  templateUrl: './land-upsert.component.html',
  styleUrl: './land-upsert.component.css',
})
export class LandUpsertComponent implements OnInit {
  readonly dialog = inject(MatDialog);
  private destroyRef = inject(DestroyRef);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private location = inject(Location);
  private serverErrorHandler = inject(ServerErrorHandlerService);
  private lostPropertiesService = inject(LostPropertiesService);
  private breadcrumb = inject(BreadcrumbService);
  private translate = inject(TranslateService);
  coOwners = signal<CoOwnerResponse[]>([]);
  isLoading = signal(false);
  landTypes = Object.keys(LandType).filter((key) => !isNaN(Number(key)));
  protected readonly LandType = LandType;
  formGroup: FormGroup;
  id: string;

  legalPersonId?: string;
  ownerPersonId?: string;

  ngOnInit(): void {
    this.buildForm();

    this.legalPersonId = this.route.snapshot.queryParamMap.get('legalPersonId');
    this.ownerPersonId = this.route.snapshot.queryParamMap.get('ownerPersonId');
    this.id = this.route.snapshot.paramMap.get('id');

    if (this.id) this.getLand();

    this.translate.onLangChange
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => {
          if (this.id) this.getLand();
        }),
      )
      .subscribe();
  }

  getLand() {
    this.isLoading.set(true);
    this.lostPropertiesService
      .getLandById(this.id)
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
      landType: new FormControl<LandType>(null, Validators.required),
      certificateNumber: new FormControl(null),
      area: new FormControl<number | null>(null, Validators.required),
      hasCertificateFiles: new FormControl(false, Validators.required),
      coOwnerIds: new FormArray([]),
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
    if (formValue.certificateNumber === '') formValue.certificateNumber = null;

    const command = this.id
      ? Object.assign(new UpdateLandCommand(), formValue, {
          id: this.id,
          coOwnerIds: this.coOwners().map((x) => x.id),
          address: Object.assign(new UpsertAddressCommand(), this.formGroup.get('address').value),
        })
      : Object.assign(new CreateLandCommand(), formValue, {
          coOwnerIds: this.coOwners().map((x) => x.id),
          address: Object.assign(new UpsertAddressCommand(), this.formGroup.get('address').value),
          legalPersonId: this.legalPersonId,
        });

    command.ownerPersonId = this.ownerPersonId ?? null;

    const request$ = this.id
      ? (this.lostPropertiesService.updateLand(command) as Observable<any>)
      : (this.lostPropertiesService.createLand(command) as Observable<any>);

    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.location.back()),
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
        data: { coOwners: this.coOwners(), personId: this.ownerPersonId },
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
  }

  protected readonly RepublicFilter = RepublicFilter;
}
