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
import { MatButton } from '@angular/material/button';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatError, MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Editor, NgxEditorModule } from 'ngx-editor';
import { MatCheckbox } from '@angular/material/checkbox';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { atLeastOneRequired } from '../../../../core/validators/one-required';
import { WhiteSpaceValidatorService } from '../../../../core/services/white-space-validator.service';
import {
  NotificationSendingType,
  NotificationsClient,
  CreateNotificationForUserCommand,
} from '../../../../web-api-client';
import { filter, finalize, switchMap, tap } from 'rxjs/operators';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { SnackbarService } from '../../../../core/services/snackbar.service';
import { ConfirmDialogComponent } from '../../../../shared/confirm-dialog/confirm-dialog.component';
import { Messages } from '../../../../core/constants/messages';

class CreateNotificationDialogComponent { }

@Component({
  selector: 'app-add-personal-notification',
  standalone: true,
  imports: [
    MatDialogTitle,
    MatDialogContent,
    MatDialogActions,
    MatButton,
    MatDialogClose,
    ReactiveFormsModule,
    MatFormField,
    MatInput,
    NgxEditorModule,
    MatCheckbox,
    TranslatePipe,
    MatLabel,
    MatError,
  ],
  templateUrl: './add-personal-notification.component.html',
  styleUrl: './add-personal-notification.component.css',
})
export class AddPersonalNotificationComponent {
  readonly data = inject<{ userId: string; fullName: string }>(MAT_DIALOG_DATA);
  #whiteSpace = inject(WhiteSpaceValidatorService);

  readonly #notificationClient = inject(NotificationsClient);
  readonly #snackbar = inject(SnackbarService);
  readonly #translate = inject(TranslateService);
  readonly #destroyRef = inject(DestroyRef);
  #dialogRef = inject(MatDialogRef<AddPersonalNotificationComponent>);
  #dialog = inject(MatDialog);

  protected formGroup: FormGroup;
  protected editor: Editor;
  protected submitted = signal(false);
  protected isLoading = signal(false);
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

    const sendingGroup = this.formGroup.get('sendingTypes') as FormGroup;

    const command = new CreateNotificationForUserCommand();
    command.userId = this.data.userId;
    command.title = this.formGroup.get('title')?.value;
    command.body = this.formGroup.get('body')?.value;

    command.sendingTypes = [];

    if (sendingGroup.get('email')?.value) {
      command.sendingTypes.push(NotificationSendingType.Email);
    }

    if (sendingGroup.get('sms')?.value) {
      command.sendingTypes.push(NotificationSendingType.Sms);
    }

    const dialogRef = this.#dialog.open(ConfirmDialogComponent);
    dialogRef.componentInstance.message = this.#translate.instant(
      Messages.CONFIRM_PERSONAL_NOTIFICATION,
      { name: this.data.fullName }
    );

    dialogRef
      .afterClosed()
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        filter(Boolean),
        tap(() => this.isLoading.set(true)),
        switchMap(() => this.#notificationClient.notifications_CreateForUser(command)),
        tap((_) => {
          this.#dialogRef.close(true);
          this.#snackbar.success(this.#translate.instant('messages.actionSucceeded'));
        }),
        finalize(() => {
          this.submitted.set(false);
          this.isLoading.set(false);
        })
      )
      .subscribe();
  }

  initForm() {
    this.editor = new Editor();
    this.formGroup = new FormGroup({
      title: new FormControl('', [Validators.required, this.#whiteSpace.noWhitespaceValidator]),
      body: new FormControl('', [
        Validators.required,
        this.#whiteSpace.requiredValidatorForEditor,
        this.#whiteSpace.noWhitespaceValidatorForEditor,
      ]),
      sendingTypes: new FormGroup({
        email: new FormControl(false),
        sms: new FormControl(false),
      }),
    });
  }
}
