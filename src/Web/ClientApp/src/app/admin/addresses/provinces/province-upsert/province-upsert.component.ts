import {ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit} from '@angular/core';
import {FormArray, FormControl, FormGroup, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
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
import {AddressesService} from "../../addresses.service";
import {
  ContentRequest, CreateProvinceCommand,
  Language, ProvinceDetailResponse, RepublicResponse, UpdateProvinceCommand
} from "../../../../web-api-client";
import {Observable} from "rxjs";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {tap} from "rxjs/operators";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {LoaderComponent} from "../../../../shared/loader/loader.component";
import {LanguageValidatorService} from "../../../../core/services/language-validator.service";
import {WhiteSpaceValidatorService} from "../../../../core/services/white-space-validator.service";

@Component({
  selector: 'app-province-upsert',
  standalone: true,
  imports: [
    FormsModule,
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatFormField,
    MatInput,
    MatLabel,
    NgForOf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatError,
    MatOption,
    MatSelect,
    NgIf,
    LoaderComponent
  ],
  templateUrl: './province-upsert.component.html',
  styleUrl: './province-upsert.component.css'
})
export class ProvinceUpsertComponent implements OnInit{
  private destroyRef = inject(DestroyRef);
  private addresses = inject(AddressesService);
  private dialogRef = inject(MatDialogRef<ProvinceUpsertComponent>);
  private languageValidator = inject(LanguageValidatorService);
  private whiteSpace = inject(WhiteSpaceValidatorService);
  readonly data = inject<ProvinceDetailResponse>(MAT_DIALOG_DATA);
  form: FormGroup;
  languages = Object.keys(Language).filter(key => !isNaN(Number(key)));
  sourceLanguage: Language;
  protected readonly language = Language;
  republics: RepublicResponse[] = [];
  isLoading = false;

  ngOnInit() {
    this.isLoading = true;
    this.buildForm(this.data ?? null);

    this.addresses.getRepublics(1, 1000).pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(res => {
        this.republics = res.items;
        this.isLoading = false;
      })
    ).subscribe()
  }

  buildForm(data?: ProvinceDetailResponse){
    this.form = new FormGroup({
      republicId: new FormControl(data?.republicId, Validators.required),
      provinceContents: new FormArray([
        new FormGroup({
          name: new FormControl(
            data?.provinceContents?.find(r=>r.language == Language.Hy)?.name,
            [Validators.required, this.whiteSpace.noWhitespaceValidator, this.languageValidator.getPattern(Language.Hy)]
          ),
          language: new FormControl(Language.Hy)
        }),
        new FormGroup({
          name: new FormControl(
            data?.provinceContents?.find(r=>r.language == Language.Ru)?.name,
            [Validators.required, this.whiteSpace.noWhitespaceValidator, this.languageValidator.getPattern(Language.Ru)]
          ),
          language: new FormControl(Language.Ru)
        }),
        new FormGroup({
          name: new FormControl(
            data?.provinceContents?.find(r=>r.language == Language.En)?.name,
            [Validators.required, this.whiteSpace.noWhitespaceValidator, this.languageValidator.getPattern(Language.En)]
          ),
          language: new FormControl(Language.En)
        })
      ])
    })
  }

  get provinceContents(){
    return this.form.get('provinceContents') as FormArray
  }

  submit(){
    if(this.form.invalid) return;

    this.isLoading = true;
    let command = !!this.data && !!this.data.id
      ? new UpdateProvinceCommand({ id: this.data.id})
      : new CreateProvinceCommand();
    command.provinceContents = this.provinceContents.value.map(x => new ContentRequest(x));
    command.republicId = this.form.get('republicId').value;

    let request$ = !!this.data && !!this.data.id
      ? this.addresses.updateProvince(command) as Observable<any>
      : this.addresses.createProvince(command)as Observable<any>;

    request$.pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(x=>{
        this.isLoading = false;
        this.dialogRef.close(true);
      })
    ).subscribe();
  };
}
