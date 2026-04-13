import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { EMPTY, finalize, Subject, take, takeUntil } from 'rxjs';
import { catchError, map, tap } from 'rxjs/operators';
import { ActivatedRoute, Router } from '@angular/router';
import {
  FormArray,
  FormBuilder,
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule, MatSuffix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { NgForOf, NgIf } from '@angular/common';
import { PhoneInputComponent } from '../../../shared/phone-input/phone-input.component';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { EmployeesService } from '../employees.service';
import {
  ActionType,
  InformationActionPermissionDto,
  InformationType,
  Language,
  PersonNameInfo,
  UpdateEmployeeCommand,
} from '../../../web-api-client';
import { Role } from '../../../core/enums/role.enum';
import { MatTooltip } from '@angular/material/tooltip';
import {
  CountryISO,
  NgxIntlTelInputModule,
  PhoneNumberFormat,
  SearchCountryField,
} from 'ngx-intl-tel-input';
import { animate, style, transition, trigger } from '@angular/animations';
import { LoaderComponent } from '../../../shared/loader/loader.component';
import { MatInput } from '@angular/material/input';
import { LanguageValidatorService } from '../../../core/services/language-validator.service';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { WhiteSpaceValidatorService } from '../../../core/services/white-space-validator.service';
import { ServerErrorHandlerService } from '../../../core/services/server-error-handler.service';
import { ValidationPatterns } from '../../../core/constants/validation-patterns';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

@Component({
  selector: 'app-employee-update',
  standalone: true,
  imports: [
    FormsModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatIcon,
    MatButtonModule,
    MatSelectModule,
    NgForOf,
    NgxIntlTelInputModule,
    PhoneInputComponent,
    ReactiveFormsModule,
    TranslatePipe,
    MatTooltip,
    LoaderComponent,
    MatInput,
    NgIf,
  ],
  templateUrl: './employee-update.component.html',
  styleUrl: './employee-update.component.css',
  animations: [
    trigger('fadeInOut', [
      transition(':enter', [
        style({ opacity: 0 }),
        animate('300ms ease-in', style({ opacity: 1 })),
      ]),
      transition(':leave', [animate('200ms ease-out', style({ opacity: 0 }))]),
    ]),
  ],
})
export class EmployeeUpdateComponent implements OnInit {
  #activatedRoute = inject(ActivatedRoute);
  private destroyRef = inject(DestroyRef);
  isLoading = signal(false); // Declare as a signal
  userId = signal('');
  dataPermissions = signal<any[]>([]);
  formGroup: FormGroup;

  #fb = inject(FormBuilder);

  #employees = inject(EmployeesService);
  #router = inject(Router);
  #whiteSpace = inject(WhiteSpaceValidatorService);
  #languageValidator = inject(LanguageValidatorService);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #serverErrorHandler = inject(ServerErrorHandlerService);

  language = Language;
  languages = Object.keys(Language).filter((key) => !isNaN(Number(key)));
  roles = Object.values(Role);

  separateDialCode = false;
  SearchCountryField = SearchCountryField;
  CountryISO = CountryISO;
  PhoneNumberFormat = PhoneNumberFormat;
  preferredCountries: CountryISO[] = [CountryISO.Armenia, CountryISO.Russia];
  oldPermissions: FormGroup[] = [];
  countryCode = '';
  isSubmitted = signal(false);
  maxLength = signal(50);

  ngOnInit() {
    this.isLoading.set(true);
    this.#activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        take(1),
        map((x) => x.data),
        tap((data) => {
          this.buildForm(data);
          this.countryCode = data.countryCode;
          this.userId.set(data.id);
          this.dataPermissions.set(data.permissions);
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();

    this.formGroup.get('role')!.valueChanges.subscribe((value) => {
      if (value === Role.Secretary) {
        // Keep old permissions
        this.oldPermissions = this.permissions.controls.map((ctrl) =>
          this.buildPermissionGroup(ctrl.value),
        );
        // Clear permissions and remove validator
        this.permissions.clear();
        this.permissions!.clearValidators();
      } else {
        if (this.permissions.length === 0) {
          if (this.oldPermissions.length)
            this.oldPermissions.forEach((ctrl) => this.permissions.push(ctrl));
          else this.permissions.push(this.buildPermissionGroup());
        }
        this.permissions!.setValidators([Validators.required]);
      }
      this.permissions!.updateValueAndValidity();
    });

    this.subscribeToLanguageChanges();
  }

  buildForm(data?: any): any {
    this.formGroup = this.#fb.group({
      language: [data.preferredLanguage, Validators.required],
      firstName: [
        data.firstName,
        [
          Validators.required,
          Validators.maxLength(this.maxLength()),
          this.#whiteSpace.noWhitespaceValidator,
          this.#languageValidator.getPattern(data.preferredLanguage),
        ],
      ],
      lastName: [
        data.lastName,
        [
          Validators.required,
          Validators.maxLength(this.maxLength()),
          this.#whiteSpace.noWhitespaceValidator,
          this.#languageValidator.getPattern(data.preferredLanguage),
        ],
      ],
      middleName: [
        data.middleName,
        [
          Validators.required,
          Validators.maxLength(this.maxLength()),
          this.#whiteSpace.noWhitespaceValidator,
          this.#languageValidator.getPattern(data.preferredLanguage),
        ],
      ],
      role: [data.role, Validators.required],
      phoneNumber: [data.phoneNumber, Validators.required],
      email: [
        data.email,
        [
          Validators.required,
          Validators.maxLength(254),
          Validators.pattern(ValidationPatterns.EMAIL),
        ],
      ],
      permissions: this.#fb.array(
        (data.permissions || []).map((permission) => this.buildPermissionGroup(permission)),
      ),
    });
  }

  informationType = InformationType;
  informationTypes = Object.keys(InformationType)
    .filter((key) => !isNaN(Number(key))) // Get numeric keys
    .map((key) => Number(key))
    .filter((value) => value !== InformationType.None); // Exclude `None`

  actionType = ActionType;
  actionTypes = Object.keys(ActionType)
    .filter((key) => !isNaN(Number(key))) // Get numeric keys
    .map((key) => Number(key))
    .filter((value) => value !== ActionType.None); // Exclude `None`

  get basicValidations() {
    return [
      Validators.required,
      this.#languageValidator.getPattern(this.formGroup.get('language').value),
      Validators.maxLength(this.maxLength()),
      this.#whiteSpace.noWhitespaceValidator,
    ];
  }

  get permissions(): FormArray {
    return this.formGroup.get('permissions') as FormArray;
  }

  buildPermissionGroup(p?: any): FormGroup {
    return this.#fb.group({
      informationType: [p?.informationType, Validators.required],
      actionTypes: [p?.actionTypes, Validators.required],
    });
  }

  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }
    this.isSubmitted.set(true);
    const phoneData = this.formGroup.get('phoneNumber').value;

    let command = new UpdateEmployeeCommand();
    command.userId = this.userId();

    command.name = new PersonNameInfo({
      firstName: this.formGroup.get('firstName').value,
      lastName: this.formGroup.get('lastName').value,
      middleName: this.formGroup.get('middleName').value,
      language: +this.formGroup.get('language').value,
    });

    command.email = this.formGroup.get('email').value;

    command.countryCode = phoneData.dialCode;
    command.phoneNumber = phoneData.e164Number.replace(phoneData.dialCode, '');

    command.role = this.formGroup.get('role').value;
    command.permissions = [];
    this.permissions.controls.forEach((control) => {
      let newPermission = new InformationActionPermissionDto();
      newPermission.informationType = control.get('informationType').value;
      newPermission.actionTypes = control.get('actionTypes').value;
      command.permissions.push(newPermission);
    });

    this.#employees
      .update(command)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((x) => {
          this.#snackbar.success(this.#translate.instant('messages.employeeUpdateSucceeded'));
          this.#router.navigate(['../../'], { relativeTo: this.#activatedRoute });
        }),
        catchError((x) => {
          this.isSubmitted.set(false);
          this.#serverErrorHandler.handleServerError(x, this.formGroup);
          this.#snackbar.error(this.#translate.instant('messages.employeeUpdateFailed'));
          return EMPTY;
        }),
      )
      .subscribe();
  }

  getAvailableInformationTypes(currentIndex: number): number[] {
    const selected = this.permissions.controls
      .map((group, i) => (i !== currentIndex ? group.get('informationType')?.value : null))
      .filter((v) => v !== null && v !== undefined);

    return this.informationTypes.map(Number).filter((type) => !selected.includes(type));
  }

  getAvailableActionTypes(): number[] {
    //const selectedInfoType = group.get('informationType')?.value;
    //if (selectedInfoType === this.informationType.FamilyMember) {
    //  return [this.actionType.Edit];
    //}
    return this.actionTypes.map(Number); // return all action types
  }

  canAddMorePermissions(): boolean {
    const selectedTypes = this.permissions.controls
      .map((control) => control.get('informationType')?.value)
      .filter((value) => value !== null && value !== undefined);

    return selectedTypes.length < this.informationTypes.length;
  }

  addPermission() {
    let group = new FormGroup({
      informationType: new FormControl(null, Validators.required),
      actionTypes: new FormControl(null, Validators.required),
    });
    // Subscribe to firstSelect changes
    group.get('informationType')!.valueChanges.subscribe((value) => {
      const second = group.get('actionTypes');
      if (value !== null && value !== undefined && value !== 0) {
        second!.enable({ emitEvent: false });
      } else {
        second!.disable({ emitEvent: false });
        second!.reset();
      }
    });
    this.permissions.push(group);
  }

  removeAction(index: number) {
    this.permissions.removeAt(index); // Remove field from the array
  }

  subscribeToLanguageChanges() {
    this.formGroup
      .get('language')
      .valueChanges.pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          this.formGroup.get('firstName').reset();
          this.formGroup.get('lastName').reset();
          this.formGroup.get('middleName').reset();

          this.formGroup.get('firstName').setValidators(this.basicValidations);
          this.formGroup.get('lastName').setValidators(this.basicValidations);
          this.formGroup.get('middleName').setValidators(this.basicValidations);
        }),
      )
      .subscribe();
  }

  protected readonly Role = Role;
  protected readonly Language = Language;
}
