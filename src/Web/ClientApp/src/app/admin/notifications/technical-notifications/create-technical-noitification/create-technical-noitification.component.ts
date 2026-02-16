import { Component, DestroyRef, inject, signal } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogActions, MatDialogClose, MatDialogContent, MatDialogRef, MatDialogTitle } from '@angular/material/dialog';
import { WhiteSpaceValidatorService } from '../../../../core/services/white-space-validator.service';
import { CreateTechnicalNotificationCommand, NotificationTargetUserType, NotificationsClient } from '../../../../web-api-client';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { SnackbarService } from '../../../../core/services/snackbar.service';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Editor, NgxEditorModule } from 'ngx-editor';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize, tap } from 'rxjs';
import { MatError, MatFormField, MatFormFieldModule, MatLabel } from '@angular/material/form-field';
import { MatInput, MatInputModule } from '@angular/material/input';
import { MatButton } from '@angular/material/button';
import { MatOption, MatSelect } from '@angular/material/select';
import { DatePipe } from '@angular/common';
import { MAT_DATE_LOCALE, MatNativeDateModule, provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatIconModule } from '@angular/material/icon';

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
    MatDatepickerModule,
    MatNativeDateModule,
    MatIconModule,

    MatFormFieldModule,
    MatNativeDateModule,
    MatDatepickerModule,
    MatInputModule,
    TranslatePipe
  ],
  providers: [
    DatePipe,
    provideNativeDateAdapter(),
    { provide: MAT_DATE_LOCALE, useValue: 'hy-am' },
  ],
  templateUrl: './create-technical-noitification.component.html',
  styleUrl: './create-technical-noitification.component.css'
})
export class CreateTechnicalNoitificationComponent {
  readonly data = inject<{ userId: string }>(MAT_DIALOG_DATA);
  #whiteSpace = inject(WhiteSpaceValidatorService);

  readonly #notificationClient = inject(NotificationsClient);
  readonly #snackbar = inject(SnackbarService);
  readonly #translate = inject(TranslateService);
  readonly #destroyRef = inject(DestroyRef);
  #dialogRef = inject(MatDialogRef<CreateTechnicalNoitificationComponent>);

  protected formGroup: FormGroup;
  protected editor: Editor;
  protected submitted = signal(false);
  constructor() {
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

    //command.title = this.formGroup.get('title')?.value;
    //command.body = this.formGroup.get('body')?.value;

    command.targetUserType = this.formGroup.get('targetUserType')?.value;

    const startDateValue = this.formGroup.get('startDate')?.value;
    const startTimeValue = this.formGroup.get('startTime')?.value;
    const endDateValue = this.formGroup.get('endDate')?.value;
    const endTimeValue = this.formGroup.get('endTime')?.value;

    command.startDate = startDateValue ? this.mergeDateAndTime(startDateValue, startTimeValue) : undefined;
    command.endDate = endDateValue ? this.mergeDateAndTime(endDateValue, endTimeValue) : undefined;

    this.#notificationClient
      .notifications_CreateTechnical(command)
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap(() => {
          this.#dialogRef.close(true);
          this.#snackbar.success(
            this.#translate.instant('messages.actionSucceeded'),
          );
        }),
        finalize(() => {
          this.submitted.set(false);
        }),
      )
      .subscribe();
  }

  initForm() {
    this.editor = new Editor();

    this.formGroup = new FormGroup({
      title: new FormControl('', [
        Validators.required,
        this.#whiteSpace.noWhitespaceValidator,
      ]),

      targetUserType: new FormControl<NotificationTargetUserType | null>(null, [
        Validators.required,
      ]),

      startDate: new FormControl<Date | null>(null, [Validators.required]),
      startTime: new FormControl<string>('00:00', [Validators.required]),

      endDate: new FormControl<Date | null>(null, [Validators.required]),
      endTime: new FormControl<string>('00:00', [Validators.required]),

      body: new FormControl('', [
        Validators.required,
        this.#whiteSpace.requiredValidatorForEditor,
        this.#whiteSpace.noWhitespaceValidatorForEditor,
      ]),
    });
  }


  targetUserTypes = [
    { value: NotificationTargetUserType.Employee, label: 'Employee' },
    { value: NotificationTargetUserType.Customer, label: 'Customer' },
    { value: NotificationTargetUserType.Both, label: 'Both' },
  ];

  private mergeDateAndTime(date: Date, time: string): Date {
    const [hours, minutes] = (time ?? '00:00').split(':').map(Number);
    const merged = new Date(date);
    merged.setHours(hours, minutes, 0, 0);
    return merged;
  }


  protected readonly NotificationTargetUserType = NotificationTargetUserType;
}
