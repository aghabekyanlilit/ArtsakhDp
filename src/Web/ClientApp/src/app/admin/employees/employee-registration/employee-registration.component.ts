import { Component, DestroyRef, inject, OnInit, signal, ViewEncapsulation } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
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
import { MatFormFieldModule, MatSuffix } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { NgFor, NgIf } from '@angular/common';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { MatIcon } from '@angular/material/icon';
import { MatTooltip } from '@angular/material/tooltip';
import { PhoneInputComponent } from '../../../shared/phone-input/phone-input.component';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { animate, style, transition, trigger } from '@angular/animations';
import { EmployeesService } from '../employees.service';
import { EMPTY, Subject, takeUntil } from 'rxjs';
import { catchError, tap } from 'rxjs/operators';
import {
  ActionType,
  InformationActionPermissionDto,
  InformationType,
  Language,
  PersonNameInfo,
  RegisterEmployeeCommand,
} from '../../../web-api-client';
import { Role } from '../../../core/enums/role.enum';
import { ActivatedRoute, Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { LanguageValidatorService } from '../../../core/services/language-validator.service';
import { LanguageSupportService } from '../../../core/services/language-support.service';
import { WhiteSpaceValidatorService } from '../../../core/services/white-space-validator.service';
import { ServerErrorHandlerService } from '../../../core/services/server-error-handler.service';
import { ValidationPatterns } from '../../../core/constants/validation-patterns';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

@Component({
  selector: 'app-employee-registration',
  standalone: true,
  imports: [
    TranslatePipe,
    FormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInput,
    MatSelectModule,
    NgIf,
    ReactiveFormsModule,
    NgxIntlTelInputModule,
    MatIcon,
    MatSuffix,
    MatTooltip,
    NgFor,
    PhoneInputComponent,
    MatDatepickerModule,
    MatCardModule,
  ],
  templateUrl: './employee-registration.component.html',
  styleUrl: './employee-registration.component.css',
  encapsulation: ViewEncapsulation.None,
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
export class EmployeeRegistrationComponent implements OnInit {
  formGroup: FormGroup;
  private destroyRef = inject(DestroyRef);
  #activatedRoute = inject(ActivatedRoute);
  #fb = inject(FormBuilder);
  #employees = inject(EmployeesService);
  #router = inject(Router);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #serverErrorHandler = inject(ServerErrorHandlerService);
  #whiteSpace = inject(WhiteSpaceValidatorService);
  #languageValidator = inject(LanguageValidatorService);
  #languageService = inject(LanguageSupportService);
  selectedLanguage =
    this.#languageService.currentLanguage[0].toUpperCase() +
    this.#languageService.currentLanguage.slice(1);

  oldPermissions: FormGroup[] = [];

  languages = Object.keys(Language).filter((key) => !isNaN(Number(key)));
  roles = Object.values(Role);
  informationTypes = Object.keys(InformationType)
    .filter((key) => !isNaN(Number(key))) // Get numeric keys
    .map((key) => Number(key))
    .filter((value) => value !== InformationType.None); // Exclude `None`
  actionTypes = Object.keys(ActionType)
    .filter((key) => !isNaN(Number(key))) // Get numeric keys
    .map((key) => Number(key))
    .filter((value) => value !== ActionType.None); // Exclude `None`

  hide = signal(true);
  isSubmitted = signal(false);
  maxLength = signal(50);

  ngOnInit(): void {
    this.buildForm();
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
        if (this.permissions.length === 0 && this.oldPermissions.length) {
          this.oldPermissions.forEach((ctrl) => this.permissions.push(ctrl));
        }
        this.permissions!.setValidators([Validators.required]);
      }
      this.permissions!.updateValueAndValidity();
    });

    this.subscribeToLanguageChanges();
  }

  buildForm(data?: any): any {
    this.formGroup = this.#fb.group({
      language: [Language[this.selectedLanguage], Validators.required],
      firstName: [
        '',
        [
          Validators.required,
          Validators.maxLength(this.maxLength()),
          this.#whiteSpace.noWhitespaceValidator,
          this.#languageValidator.getPattern(Language[this.selectedLanguage]),
        ],
      ],
      lastName: [
        '',
        [
          Validators.required,
          Validators.maxLength(this.maxLength()),
          this.#whiteSpace.noWhitespaceValidator,
          this.#languageValidator.getPattern(Language[this.selectedLanguage]),
        ],
      ],
      middleName: [
        '',
        [
          Validators.required,
          Validators.maxLength(this.maxLength()),
          this.#whiteSpace.noWhitespaceValidator,
          this.#languageValidator.getPattern(Language[this.selectedLanguage]),
        ],
      ],
      role: ['', Validators.required],
      phoneNumber: ['', Validators.required],
      email: [
        '',
        [
          Validators.required,
          Validators.maxLength(254),
          Validators.pattern(ValidationPatterns.EMAIL),
        ],
      ],
      password: [
        '',
        [Validators.required, Validators.pattern(/^(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,32}$/)],
      ],
      permissions: new FormArray([
        new FormGroup({
          informationType: new FormControl(null, Validators.required),
          actionTypes: new FormControl(null, Validators.required),
          //In case it's necessary to disable ActionType until InformationType is selected.
          //actionType: new FormControl({ value: null, disabled: true }, Validators.required)
        }),
      ]),
    });
  }

  get basicValidations() {
    return [
      Validators.required,
      this.#languageValidator.getPattern(this.formGroup.get('language').value),
      Validators.maxLength(this.maxLength()),
      this.#whiteSpace.noWhitespaceValidator,
    ];
  }

  get languageControl(): any {
    return this.formGroup.get('language');
  }

  get permissions(): FormArray {
    return this.formGroup.get('permissions') as FormArray;
  }

  // Helper to build a new permission group or clone from values
  buildPermissionGroup(value?: any): FormGroup {
    return new FormGroup({
      informationType: new FormControl(value?.informationType ?? null),
      actionTypes: new FormControl(value?.actionTypes ?? null),
    });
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
    if (this.permissions.controls.length > 1) {
      this.permissions.removeAt(index); // Remove field from the array
    }
  }

  clickEvent(event: MouseEvent) {
    this.hide.set(!this.hide());
    event.stopPropagation();
  }

  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }
    this.isSubmitted.set(true);
    const phoneData = this.formGroup.get('phoneNumber').value;

    let command = Object.assign(this.formGroup.value, new RegisterEmployeeCommand());
    command.countryCode = phoneData.dialCode;
    command.phoneNumber = phoneData.e164Number.replace(phoneData.dialCode, '');

    command.name = new PersonNameInfo({
      firstName: this.formGroup.get('firstName')?.value,
      lastName: this.formGroup.get('lastName')?.value,
      middleName: this.formGroup.get('middleName')?.value,
      language: +this.formGroup.get('language')?.value,
    });

    command.permissions = this.permissions.controls
      .map((control) => {
        const informationType = control.get('informationType')?.value;
        const actionTypes = control.get('actionTypes')?.value;

        if (!informationType || !actionTypes?.length) return null;

        const permission = new InformationActionPermissionDto();
        permission.informationType = informationType;
        permission.actionTypes = actionTypes;
        return permission;
      })
      .filter((p) => p !== null);

    const request$: any = this.#employees.create(command);
    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => {
          this.#snackbar.success(this.#translate.instant('messages.employeeRegistrationSucceeded'));
          this.#router.navigate(['../'], { relativeTo: this.#activatedRoute });
        }),
        catchError((x) => {
          this.isSubmitted.set(false);
          this.#serverErrorHandler.handleServerError(x, this.formGroup);
          this.#snackbar.error(this.#translate.instant('messages.employeeRegistrationFailed'));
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

  getAvailableActionTypes(group: any): number[] {
    return this.actionTypes.map(Number); // return all action types
  }

  canAddMorePermissions(): boolean {
    const selectedTypes = this.permissions.controls
      .map((control) => control.get('informationType')?.value)
      .filter((value) => value !== null && value !== undefined);
    return selectedTypes.length < this.informationTypes.length;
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
  protected readonly InformationType = InformationType;
  protected readonly ActionType = ActionType;
}
