import {ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {AsyncPipe, NgIf} from "@angular/common";
import {CoOwnerComponent} from "../co-owner/co-owner.component";
import {FormControl, FormGroup, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
import {MatButton} from "@angular/material/button";
import {MatDatepicker, MatDatepickerInput, MatDatepickerToggle} from "@angular/material/datepicker";
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle
} from "@angular/material/dialog";
import {MatFormField, MatLabel, MatSuffix} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {TranslatePipe} from "@ngx-translate/core";
import {LostPropertiesService} from "../lost-properties.service";
import { CoOwnerResponse, Language, PersonBasicCommand, CreateCoOwnerCommand, PersonNameInfo } from "../../web-api-client";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {catchError, tap} from "rxjs/operators";
import {MatOption, provideNativeDateAdapter} from "@angular/material/core";
import {MatCheckbox} from "@angular/material/checkbox";
import {MatSelect} from "@angular/material/select";
import {ServerErrorHandlerService} from "../../core/services/server-error-handler.service";
import {throwError} from "rxjs";
import { LoaderComponent } from "../../shared/loader/loader.component";

@Component({
  selector: 'app-create-co-owner-dialog',
  standalone: true,
  imports: [
    AsyncPipe,
    CoOwnerComponent,
    FormsModule,
    MatButton,
    MatDatepicker,
    MatDatepickerInput,
    MatDatepickerToggle,
    MatDialogActions,
    MatDialogContent,
    MatDialogTitle,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatSuffix,
    ReactiveFormsModule,
    TranslatePipe,
    MatCheckbox,
    MatSelect,
    MatOption,
    LoaderComponent,
    NgIf
  ],
  templateUrl: './create-co-owner-dialog.component.html',
  styleUrl: './create-co-owner-dialog.component.css',
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class CreateCoOwnerDialogComponent implements OnInit{
  private dialogRef = inject(MatDialogRef<CreateCoOwnerDialogComponent>);
  private destroyRef = inject(DestroyRef);
  private lostPropertiesService = inject(LostPropertiesService);
  private serverErrorHandler = inject(ServerErrorHandlerService);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  form: FormGroup;
  isLoading = signal(false);

  ngOnInit() {
    this.form = new FormGroup({
      firstName: new FormControl('', Validators.required),
      lastName: new FormControl('', Validators.required),
      middleName: new FormControl('', Validators.required),
      isLocalCitizen: new FormControl(false),
      birthdate: new FormControl('', Validators.required),
      language: new FormControl('', Validators.required),
      socialCard: new FormControl('',
        [Validators.required, Validators.maxLength(10), Validators.minLength(10)]),
    })

    this.form.get('socialCard').patchValue(this.data?.socialCard);
    this.form.get('birthdate').patchValue(this.data?.birthdate);
  }

  submit(){
    if(this.form.invalid)
      return;

    this.isLoading.set(true);

    const formValue = this.form.value;

    const command: CreateCoOwnerCommand = {
      basic: {
        name: {
          language: formValue.language,
          firstName: formValue.firstName as string | undefined,
          lastName: formValue.lastName as string | undefined,
          middleName: formValue.middleName as string | undefined
        } as PersonNameInfo,
        isLocalCitizen: formValue.isLocalCitizen as boolean | undefined,
        socialCard: formValue.isLocalCitizen ? (formValue.socialCard as string) : null,
        birthdate: formValue.birthdate?.toISOString?.() as string | undefined
      } as PersonBasicCommand
    } as CreateCoOwnerCommand;

    this.lostPropertiesService.createCoOwner(command).pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(res => {
        this.dialogRef.close(new CoOwnerResponse(
          { id: res, socialCard: command.basic.socialCard, fullName: command.basic.name.firstName + " " + command.basic.name.lastName }
        ));
      }),
      catchError(res => {
        console.log(res)
        this.isLoading.set(false);
        this.serverErrorHandler.handleServerError(res, this.form)
        return throwError(() => res)
      })
    ).subscribe()
  }

  protected readonly Language = Language;
}
