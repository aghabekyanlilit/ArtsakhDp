import { Component, DestroyRef, inject, signal } from '@angular/core';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
  MatDialog,
} from '@angular/material/dialog';
import { ConfirmDialogComponent } from '../../../../shared/confirm-dialog/confirm-dialog.component';
import { Messages } from '../../../../core/constants/messages';
import { WhiteSpaceValidatorService } from '../../../../core/services/white-space-validator.service';
import {
  CreateTechnicalNotificationCommand,
  NotificationTargetUserType,
  NotificationsClient,
  Language,
  NotificationTranslationDto,
} from '../../../../web-api-client';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { SnackbarService } from '../../../../core/services/snackbar.service';
import {
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators,
  AbstractControl,
  ValidationErrors,
} from '@angular/forms';
import { Editor, NgxEditorModule } from 'ngx-editor';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, finalize, switchMap, tap } from 'rxjs';
import { MatError, MatFormField, MatFormFieldModule, MatLabel } from '@angular/material/form-field';
import { MatInput, MatInputModule } from '@angular/material/input';
import { MatButton } from '@angular/material/button';
import { MatOption, MatSelect } from '@angular/material/select';
import { DatePipe } from '@angular/common';
import {
  DateAdapter,
  MAT_DATE_LOCALE,
  MatNativeDateModule,
  provideNativeDateAdapter,
} from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatIconModule } from '@angular/material/icon';
import { MatTabsModule } from '@angular/material/tabs';
import { LanguageSupportService } from '../../../../core/services/language-support.service';

type LangKey = 'hy' | 'ru' | 'en';
@Component({
  selector: 'app-create-technical-noitification',
  standalone: true,
  imports: [
    TranslatePipe,
    MatLabel,
    MatError,
    ReactiveFormsModule,
    MatFormField,
    MatInput,
    MatDialogTitle,
    MatDialogContent,
    MatDialogActions,
    MatButton,
    NgxEditorModule,
    MatDialogClose,
    MatSelect,
    MatOption,
    MatTabsModule,
    MatDatepickerModule,
    MatNativeDateModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
  ],
  providers: [
    DatePipe,
    provideNativeDateAdapter(),
  ],
  templateUrl: './create-technical-noitification.component.html',
  styleUrl: './create-technical-noitification.component.css',
})
export class CreateTechnicalNoitificationComponent {
  readonly data = inject<{ userId: string }>(MAT_DIALOG_DATA);
  #whiteSpace = inject(WhiteSpaceValidatorService);

  readonly #notificationClient = inject(NotificationsClient);
  readonly #snackbar = inject(SnackbarService);
  readonly #translate = inject(TranslateService);
  readonly #destroyRef = inject(DestroyRef);
  #dialogRef = inject(MatDialogRef<CreateTechnicalNoitificationComponent>);
  #dialog = inject(MatDialog);

  protected formGroup: FormGroup;
  protected editor: Editor;
  protected submitted = signal(false);
  protected isLoading = signal(false);

  protected readonly languages = [
    { key: 'hy' as const, label: 'Հայերեն', enum: Language.Hy },
    { key: 'ru' as const, label: 'Русский', enum: Language.Ru },
    { key: 'en' as const, label: 'English', enum: Language.En },
  ];

  protected editors: Record<LangKey, Editor> = {
    hy: new Editor(),
    ru: new Editor(),
    en: new Editor(),
  };
  constructor(
    private _adapter: DateAdapter<any>,
    private _languageService: LanguageSupportService
  ) {
    this._adapter.setLocale(this._languageService.localeMappingValue);
    this.initForm();
  }
  submit() {
    this.submitted.set(true);

    this.formGroup.markAllAsTouched();
    this.formGroup.updateValueAndValidity();

    if (this.formGroup.invalid) {
      this.submitted.set(false);
      return;
    }

    const command = new CreateTechnicalNotificationCommand();

    command.translations = this.languages.map((l) => {
      const g = this.translationGroup(l.key);

      const dto = new NotificationTranslationDto();
      dto.language = l.enum;
      dto.title = g.get('title')?.value;
      dto.body = g.get('body')?.value;

      return dto;
    });

    command.targetUserType = this.formGroup.get('targetUserType')?.value;

    const startDateValue = this.formGroup.get('startDate')?.value;
    const startTimeValue = this.formGroup.get('startTime')?.value;
    const endDateValue = this.formGroup.get('endDate')?.value;
    const endTimeValue = this.formGroup.get('endTime')?.value;

    command.startDate = startDateValue
      ? this.#mergeDateAndTime(startDateValue, startTimeValue)
      : undefined;
    command.endDate = endDateValue ? this.#mergeDateAndTime(endDateValue, endTimeValue) : undefined;

    const dialogRef = this.#dialog.open(ConfirmDialogComponent);
    dialogRef.componentInstance.message = this.#translate.instant(Messages.CONFIRM_TECHNICAL_NOTIFICATION);

    dialogRef
      .afterClosed()
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        filter(Boolean),
        tap(() => this.isLoading.set(true)),
        switchMap(() => this.#notificationClient.notifications_CreateTechnical(command)),
        tap(() => {
          this.#dialogRef.close(true);
          this.#snackbar.success(this.#translate.instant('messages.actionSucceeded'));
        }),
        finalize(() => {
          this.submitted.set(false);
          this.isLoading.set(false);
        }),
      )
      .subscribe();
  }

  initForm() {
    this.editor = new Editor();

    this.formGroup = new FormGroup(
      {
        targetUserType: new FormControl<NotificationTargetUserType | null>(null, [
          Validators.required,
        ]),

        startDate: new FormControl<Date | null>(null, [Validators.required]),
        startTime: new FormControl<string>('00:00', [Validators.required]),

        endDate: new FormControl<Date | null>(null, [Validators.required]),
        endTime: new FormControl<string>('00:00', [Validators.required]),
        translations: new FormGroup({
          hy: this.#createTranslationGroup(),
          ru: this.#createTranslationGroup(),
          en: this.#createTranslationGroup(),
        }),
      },
      { validators: this.dateRangeValidator.bind(this) },
    );
  }

  dateRangeValidator(control: AbstractControl): ValidationErrors | null {
    const startDate = control.get('startDate')?.value;
    const startTime = control.get('startTime')?.value;
    const endDate = control.get('endDate')?.value;
    const endTime = control.get('endTime')?.value;

    if (startDate && endDate) {
      const start = this.#mergeDateAndTime(startDate, startTime);
      const end = this.#mergeDateAndTime(endDate, endTime);

      if (end <= start) {
        return { dateTimeRangeInvalid: true };
      }
    }

    return null;
  }

  targetUserTypes = [
    { value: NotificationTargetUserType.Employee, label: 'Employee' },
    { value: NotificationTargetUserType.Customer, label: 'Customer' },
    { value: NotificationTargetUserType.Both, label: 'Both' },
  ];

  #mergeDateAndTime(date: Date, time: string): Date {
    const [hours, minutes] = (time ?? '00:00').split(':').map(Number);
    const merged = new Date(date);
    merged.setHours(hours, minutes, 0, 0);
    return merged;
  }

  #createTranslationGroup() {
    return new FormGroup({
      title: new FormControl('', [Validators.required, this.#whiteSpace.noWhitespaceValidator]),
      body: new FormControl('', [
        Validators.required,
        this.#whiteSpace.requiredValidatorForEditor,
        this.#whiteSpace.noWhitespaceValidatorForEditor,
      ]),
    });
  }

  protected translationGroup(lang: LangKey): FormGroup {
    return this.formGroup.get(['translations', lang]) as FormGroup;
  }

  protected readonly NotificationTargetUserType = NotificationTargetUserType;

  ngOnDestroy() {
    Object.values(this.editors).forEach((e) => e?.destroy());
  }
}
