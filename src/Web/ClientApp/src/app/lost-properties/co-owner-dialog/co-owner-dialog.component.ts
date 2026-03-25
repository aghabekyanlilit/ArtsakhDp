import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { formatDate, NgIf } from '@angular/common';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import {
  MAT_DIALOG_DATA,
  MatDialog,
  MatDialogModule,
  MatDialogRef,
} from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { LostPropertiesService } from '../lost-properties.service';
import { CoOwnerComponent } from '../co-owner/co-owner.component';
import {
    CoOwnerIdentityInfo,
  CoOwnerResponse,
  CreateCoOwnerCommand,
  Language,
  PersonBasicCommand,
  PersonNameInfo,
} from '../../web-api-client';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatIcon } from '@angular/material/icon';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, tap } from 'rxjs/operators';
import { throwError } from 'rxjs';
import { LoaderComponent } from '../../shared/loader/loader.component';
import { SnackbarService } from '../../core/services/snackbar.service';
import { MatCard, MatCardContent } from '@angular/material/card';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatStep, MatStepLabel, MatStepper } from '@angular/material/stepper';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { MatSelect } from '@angular/material/select';
import { ServerErrorHandlerService } from '../../core/services/server-error-handler.service';
import { LanguageValidatorService } from '../../core/services/language-validator.service';

export class CoOwnerDialogData {
  isLegal: boolean = false;
  coOwners: CoOwnerResponse[];
  personId: string;
}

@Component({
  selector: 'app-co-owner-dialog',
  standalone: true,
  imports: [
    MatButtonModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatAutocompleteModule,
    NgIf,
    CoOwnerComponent,
    MatDatepickerModule,
    MatIcon,
    LoaderComponent,
    MatCard,
    MatCardContent,
    MatCheckbox,
    MatStep,
    MatStepLabel,
    MatStepper,
    NgxIntlTelInputModule,
    MatSelect,
  ],
  templateUrl: './co-owner-dialog.component.html',
  styleUrl: './co-owner-dialog.component.css',
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CoOwnerDialogComponent implements OnInit {
  private dialogRef = inject(MatDialogRef<CoOwnerDialogComponent>);
  private destroyRef = inject(DestroyRef);
  readonly data = inject<CoOwnerDialogData>(MAT_DIALOG_DATA);
  private lostPropertiesService = inject(LostPropertiesService);
  private serverErrorHandler = inject(ServerErrorHandlerService);
  private dialog = inject(MatDialog);
  private languageValidator = inject(LanguageValidatorService);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  @ViewChild(MatStepper) stepper!: MatStepper;
  form: FormGroup;
  createCoOwnerForm: FormGroup;
  isLoading = signal(false);
  searchedCoOwner = signal<CoOwnerResponse | null>(null);
  //for birthdate picker
  readonly maxDate = new Date();

  ngOnInit() {
    this.form = new FormGroup({
      socialCard: new FormControl('', [
        Validators.required,
        Validators.maxLength(10),
        Validators.minLength(10),
      ]),
      birthdate: new FormControl('', Validators.required),
      notCitizen: new FormControl(false),
    });

    this.subscribeToNotCitizenChanges();
  }

  submit() {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    if (!!this.form.get('notCitizen').value) {
      this.buildCreateCoOwnerForm();
      this.subscribeToLanguageChanges();
      this.patchSSNAndBirthdate();
      this.stepper.selected.completed = true;
      this.stepper.next();
      return;
    }
    this.isLoading.set(true);

    let ssn = this.form.get('socialCard').value;
    let birthdate = formatDate(this.form.get('birthdate').value, 'yyyy-MM-dd', 'hy-AM');
    this.lostPropertiesService
      .getCoOwnerBySSN(ssn, birthdate, this.data.personId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          this.isLoading.set(false);

          if (res.failed) {
            this.#snackbar.error(this.#translate.instant(`serverErrors.${res.error.code}`));

            this.searchedCoOwner.set(null);
            return;
          }

          const coOwner = res.value;
          const alreadyAdded = this.data.coOwners.some((c) => c.id === coOwner?.id);

          if (alreadyAdded) {
            this.searchedCoOwner.set(null);
            this.#snackbar.error(this.#translate.instant(`serverErrors.PERSON_ALREADY_ATTACHED`));
            return;
          }

          if (!coOwner) {
            this.buildCreateCoOwnerForm();
            this.subscribeToLanguageChanges();
            this.patchSSNAndBirthdate();
          }

          this.searchedCoOwner.set(coOwner);
          this.stepper.selected.completed = true;
          this.stepper.next();
        }),
      )
      .subscribe();
  }

  submitSecondStage(): void {
    this.dialogRef.close(this.searchedCoOwner());
  }

  submitCoOwnerCreate() {
    if (this.createCoOwnerForm.invalid) return;

    this.isLoading.set(true);
    const formValue = this.createCoOwnerForm.value;

    const command: CreateCoOwnerCommand = {
      basic: {
        name: {
          language: formValue.language,
          firstName: formValue.firstName as string | undefined,
          lastName: formValue.lastName as string | undefined,
          middleName: formValue.middleName as string | undefined,
        } as PersonNameInfo,
        birthdate: this.createCoOwnerForm.get('birthdate')?.value,
        // ownershipPercentage: this.createCoOwnerForm.get('ownershipPercentage')?.value
      } as PersonBasicCommand,
      identity: {
        isLocalCitizen: !this.form.get('notCitizen').value,
        socialCard: this.form.get('notCitizen').value
          ? null
          : this.createCoOwnerForm.get('socialCard').value,
      } as CoOwnerIdentityInfo
    } as CreateCoOwnerCommand;

    this.lostPropertiesService
      .createCoOwner(command)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          this.dialogRef.close(res);
        }),
        catchError((res) => {
          this.isLoading.set(false);
          this.serverErrorHandler.handleServerError(res, this.form);
          return throwError(() => res);
        }),
      )
      .subscribe();
  }

  subscribeToNotCitizenChanges() {
    this.form
      .get('notCitizen')
      .valueChanges.pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((value) => {
          this.searchedCoOwner.set(null);
          this.createCoOwnerForm?.reset('', { emitEvent: false });

          if (value) {
            this.form.get('socialCard').reset();
            this.form.get('socialCard').disable();
            this.form.get('socialCard').removeValidators(Validators.required);
            this.form.get('birthdate').reset();
            this.form.get('birthdate').disable();
            this.form.get('birthdate').removeValidators(Validators.required);
          } else {
            this.stepper.selected.completed = false;
            this.form.get('socialCard').enable();
            this.form.get('socialCard').addValidators(Validators.required);
            this.form.get('socialCard').updateValueAndValidity();
            this.form.get('birthdate').enable();
            this.form.get('birthdate').addValidators(Validators.required);
            this.form.get('birthdate').updateValueAndValidity();
          }
        }),
      )
      .subscribe();
  }

  buildCreateCoOwnerForm() {
    if (!!this.createCoOwnerForm) return;

    this.createCoOwnerForm = new FormGroup({
      firstName: new FormControl('', Validators.required),
      lastName: new FormControl('', Validators.required),
      middleName: new FormControl('', Validators.required),
      birthdate: new FormControl('', Validators.required),
      language: new FormControl('', Validators.required),
      ownershipPercentage: new FormControl(),
      socialCard: new FormControl('', [
        Validators.required,
        Validators.maxLength(10),
        Validators.minLength(10),
      ]),
    });
  }

  subscribeToLanguageChanges() {
    this.createCoOwnerForm
      .get('language')
      .valueChanges.pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          console.log('ooooooooooooooooooo');
          this.createCoOwnerForm.get('firstName').reset();
          this.createCoOwnerForm.get('lastName').reset();
          this.createCoOwnerForm.get('middleName').reset();

          this.createCoOwnerForm
            .get('firstName')
            .setValidators([Validators.required, this.languageValidator.getPattern(res)]);
          this.createCoOwnerForm
            .get('lastName')
            .setValidators([Validators.required, this.languageValidator.getPattern(res)]);
          this.createCoOwnerForm
            .get('middleName')
            .setValidators([Validators.required, this.languageValidator.getPattern(res)]);
        }),
      )
      .subscribe();
  }

  patchSSNAndBirthdate() {
    if (this.form.get('notCitizen') && this.form.get('notCitizen').value) {
      this.createCoOwnerForm.get('socialCard')?.clearValidators();
    } else {
      this.createCoOwnerForm.get('birthdate')?.patchValue(this.form.get('birthdate')?.value);
      this.createCoOwnerForm.get('socialCard')?.patchValue(this.form.get('socialCard')?.value);
      this.createCoOwnerForm.get('socialCard')?.disable();
      this.createCoOwnerForm.get('birthdate')?.disable();
    }
  }

  protected readonly Language = Language;
}
