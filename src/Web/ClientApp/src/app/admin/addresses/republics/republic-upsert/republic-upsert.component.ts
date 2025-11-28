import {ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit} from '@angular/core';
import {
  FormArray,
  FormBuilder,
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators
} from "@angular/forms";
import {MatButton} from "@angular/material/button";
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle
} from "@angular/material/dialog";
import {MatError, MatFormField, MatLabel} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {NgForOf, NgIf} from "@angular/common";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {TranslatePipe} from "@ngx-translate/core";
import {LanguageValidatorService} from "../../../../core/services/language-validator.service";
import {PeopleService} from "../../../people/people.service";
import {Observable, Subject} from "rxjs";
import {
  ContentRequest,
  CreateRepublicCommand,
  Language,
  RepublicDetailResponse,
  RepublicResponse, UpdateRepublicCommand
} from "../../../../web-api-client";
import {AddressesService} from "../../addresses.service";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {tap} from "rxjs/operators";
import {LoaderComponent} from "../../../../shared/loader/loader.component";
import {WhiteSpaceValidatorService} from "../../../../core/services/white-space-validator.service";

@Component({
  selector: 'app-republic-upsert',
  standalone: true,
  imports: [
    FormsModule,
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatError,
    MatFormField,
    MatInput,
    MatLabel,
    NgForOf,
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    LoaderComponent
  ],
  templateUrl: './republic-upsert.component.html',
  styleUrl: './republic-upsert.component.css'
})
export class RepublicUpsertComponent implements OnInit{
  private destroyRef = inject(DestroyRef);
  private languageValidator = inject(LanguageValidatorService);
  private addresses = inject(AddressesService);
  private dialogRef = inject(MatDialogRef<RepublicUpsertComponent>);
  private whiteSpace = inject(WhiteSpaceValidatorService);
  readonly data = inject<RepublicDetailResponse>(MAT_DIALOG_DATA);
  form: FormGroup;
  languages = Object.keys(Language).filter(key => !isNaN(Number(key)));
  sourceLanguage: Language;
  protected readonly language = Language;
  isLoading = false;

  ngOnInit() {
    this.buildForm(this.data ?? null);
  }

  buildForm(data?: RepublicDetailResponse){
    this.form = new FormGroup({
      republicContents: new FormArray([
        new FormGroup({
          name: new FormControl(
            data?.republicContents?.find(r=>r.language == Language.Hy)?.name,
            [Validators.required, this.whiteSpace.noWhitespaceValidator, this.languageValidator.getPattern(Language.Hy)]
          ),
          language: new FormControl(Language.Hy)
        }),
        new FormGroup({
          name: new FormControl(
            data?.republicContents?.find(r=>r.language == Language.Ru)?.name,
            [Validators.required, this.whiteSpace.noWhitespaceValidator, this.languageValidator.getPattern(Language.Ru)]
          ),
          language: new FormControl(Language.Ru)
        }),
        new FormGroup({
          name: new FormControl(
            data?.republicContents?.find(r=>r.language == Language.En)?.name,
            [Validators.required, this.whiteSpace.noWhitespaceValidator, this.languageValidator.getPattern(Language.En)]
          ),
          language: new FormControl(Language.En)
        })
      ])
    })
  }

  get republicContents(){
    return this.form.get('republicContents') as FormArray
  }

  submit(){
    if(this.form.invalid) return;

    this.isLoading = true;
    let command = !!this.data && !!this.data.id
      ? new UpdateRepublicCommand({ id: this.data.id})
      : new CreateRepublicCommand();
    command.republicContents = this.republicContents.value.map(x => new ContentRequest(x));

    let request$ = !!this.data && !!this.data.id
      ? this.addresses.updateRepublic(command) as Observable<any>
      : this.addresses.createRepublic(command)as Observable<any>;

    request$.pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(x=>{
        this.isLoading = false;
        this.dialogRef.close(true);
      })
    ).subscribe();
  };
}
