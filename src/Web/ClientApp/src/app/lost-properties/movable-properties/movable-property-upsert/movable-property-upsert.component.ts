import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatError, MatFormField, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatOption } from '@angular/material/autocomplete';
import { MatSelect } from '@angular/material/select';
import { NgForOf, NgIf, Location } from '@angular/common';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import {
  CoOwnerResponse,
  CreateMovablePropertyCommand,
  MovablePropertyType,
  UpdateMovablePropertyCommand,
} from '../../../web-api-client';
import {
  MatDatepicker,
  MatDatepickerInput,
  MatDatepickerToggle,
} from '@angular/material/datepicker';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { LostPropertiesService } from '../../lost-properties.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, tap } from 'rxjs/operators';
import { filter, finalize, Observable, throwError } from 'rxjs';
import { CoOwnerDialogComponent } from '../../co-owner-dialog/co-owner-dialog.component';
import { CoOwnerComponent } from '../../co-owner/co-owner.component';
import { LoaderComponent } from '../../../shared/loader/loader.component';
import { ServerErrorHandlerService } from '../../../core/services/server-error-handler.service';
import { MatTooltip } from '@angular/material/tooltip';
import { BreadcrumbService } from '../../../shared/breadcrumb/breadcrumb.service';

@Component({
  selector: 'app-movable-property-upsert',
  standalone: true,
  imports: [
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
    MatDatepicker,
    MatDatepickerInput,
    MatDatepickerToggle,
    MatSuffix,
    CoOwnerComponent,
    MatError,
    LoaderComponent,
    MatTooltip,
  ],
  templateUrl: './movable-property-upsert.component.html',
  styleUrl: './movable-property-upsert.component.css',
})
export class MovablePropertyUpsertComponent implements OnInit {
  readonly dialog = inject(MatDialog);
  private destroyRef = inject(DestroyRef);
  private route = inject(ActivatedRoute);
  private lostPropertiesService = inject(LostPropertiesService);
  private location = inject(Location);
  private serverErrorHandler = inject(ServerErrorHandlerService);
  private router = inject(Router);
  private breadcrumb = inject(BreadcrumbService);
  private translate = inject(TranslateService);
  coOwners = signal<CoOwnerResponse[]>([]);
  isLoading = signal(false);
  movablePropertyTypes = Object.keys(MovablePropertyType).filter((key) => !isNaN(Number(key)));
  protected readonly MovablePropertyType = MovablePropertyType;
  formGroup: FormGroup;
  id: string;

  legalPersonId?: string;
  ownerPersonId?: string;

  ngOnInit(): void {
    this.buildForm();

    this.legalPersonId = this.route.snapshot.queryParamMap.get('legalPersonId');
    this.ownerPersonId = this.route.snapshot.queryParamMap.get('ownerPersonId');
    this.id = this.route.snapshot.paramMap.get('id');

    if (this.id) this.getMovableProperty();

    this.translate.onLangChange
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => {
          if (this.id) this.getMovableProperty();
        }),
      )
      .subscribe();
  }

  getMovableProperty() {
    this.isLoading.set(true);
    this.lostPropertiesService
      .getMovablePropertyById(this.id)
      .pipe(
        tap((res) => {
          this.id = res.id;
          this.formGroup.patchValue(res);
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
      type: new FormControl(null, Validators.required),
      brand: new FormControl(null, Validators.required),
      bodyType: new FormControl(null, Validators.required),
      releaseDate: new FormControl(null),
      vinCode: new FormControl(null),
      registrationNumber: new FormControl(null),
      hasCertificateFiles: new FormControl(false),
      hasTechnicalPassportFiles: new FormControl(false),
    });
  }

  onSubmit() {
    this.formGroup.markAllAsTouched();
    if (this.formGroup.invalid) return;

    this.isLoading.set(true);

    const formValue = { ...this.formGroup.value };
    if (formValue.vinCode === '') formValue.vinCode = null;
    if (formValue.registrationNumber === '') formValue.registrationNumber = null;

    const command = this.id
      ? Object.assign(new UpdateMovablePropertyCommand(), formValue, {
          id: this.id,
          coOwnerIds: this.coOwners().map((x) => x.id),
        })
      : Object.assign(new CreateMovablePropertyCommand(), formValue, {
          coOwnerIds: this.coOwners().map((x) => x.id),
          legalPersonId: this.legalPersonId,
        });

    command.ownerPersonId = this.ownerPersonId ?? null;

    const request$ = this.id
      ? (this.lostPropertiesService.updateMovableProperty(command) as Observable<any>)
      : (this.lostPropertiesService.createMovableProperty(command) as Observable<any>);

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
}
