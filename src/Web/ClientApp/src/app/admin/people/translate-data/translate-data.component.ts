import {Component, inject, OnInit} from '@angular/core';
import {PeopleService} from "../people.service";
import {MAT_DIALOG_DATA, MatDialogModule, MatDialogRef} from "@angular/material/dialog";
import {MatButtonModule} from "@angular/material/button";
import {TranslatePipe} from "@ngx-translate/core";
import {
  FormArray,
  FormBuilder,
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule
} from "@angular/forms";
import {Language, PersonTranslationDto} from "../../../web-api-client";
import {MatError, MatFormFieldModule} from "@angular/material/form-field";
import {MatInputModule} from "@angular/material/input";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {NgForOf, NgIf} from "@angular/common";
import {catchError, tap} from "rxjs/operators";
import {MatCardModule} from "@angular/material/card";
import {EMPTY, Subject, takeUntil} from "rxjs";
import {LanguageValidatorService} from "../../../core/services/language-validator.service";

@Component({
  selector: 'app-translate-data',
  standalone: true,
  imports: [
    MatDialogModule,
    MatButtonModule,
    TranslatePipe,
    FormsModule,
    MatFormFieldModule,
    MatInputModule,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    NgForOf,
    MatCardModule,
    NgIf,
    MatError
  ],
  templateUrl: './translate-data.component.html',
  styleUrl: './translate-data.component.css'
})
export class TranslateDataComponent implements OnInit {
  #languageValidator = inject(LanguageValidatorService);
  #people = inject(PeopleService);
  #fb = inject(FormBuilder);
  #dialogRef = inject(MatDialogRef<TranslateDataComponent>);

  readonly data = inject<any>(MAT_DIALOG_DATA);

  formGroup: FormGroup;

  private ondestroy$: Subject<void> = new Subject<void>();

  languages = Object.keys(Language).filter(key => !isNaN(Number(key)));
  personTranslations = [];
  sourceLanguage: Language;

  ngOnInit() {
    this.buildForm();
    this.#people.getPersonTranslations(this.data.personId).pipe(
      tap(x => {
          this.buildFields(x.translations);
          this.sourceLanguage = x.preferredLanguage;
        }
      )
    ).subscribe()
  }

  buildForm(): any {
    this.formGroup = this.#fb.group({
      translations:
        this.#fb.array([])
    })
  }

  //(data.translations || []).map(translation => this.buildTranslationGroup(translation))

  buildFields(personTranslations: any[]) {
    this.languages.forEach(lang => {
      const existing = personTranslations.find(item => item.language == lang);
      this.translations.push(
        this.#fb.group({
          language: [+lang],
          firstname: new FormControl(existing ? existing.firstname : '', [this.#languageValidator.getPattern(+lang)]),
          lastname: new FormControl(existing ? existing.lastname : '', [this.#languageValidator.getPattern(+lang)]),
          middlename: new FormControl(existing ? existing.middlename : '', [this.#languageValidator.getPattern(+lang)])
        })
      );
    });
  }

  get translations(): FormArray {
    return this.formGroup.get('translations') as FormArray;
  }

  get firstname() {
    return this.formGroup.get('firstname');
  }

  get lastname() {
    return this.formGroup.get('lastname');
  }

  get middlename() {
    return this.formGroup.get('middlename');
  }

  submit() {
    if (this.formGroup.invalid) {
      return;
    }
    let translations: PersonTranslationDto[] = [];
    this.formGroup.value.translations.map(x => {
      const tr = new PersonTranslationDto();
      tr.language = x.language;
      tr.firstname = x.firstname;
      tr.lastname = x.lastname;
      tr.middlename = x.middlename;
      translations.push(tr);
    });

    this.#people.translatePersonalData(this.data.personId, translations).pipe(
      takeUntil(this.ondestroy$),
      tap(x => {
        this.#dialogRef.close(true);
      }),
      catchError(x => {
        return EMPTY;
      })
    ).subscribe();
  }

  protected readonly Language = Language;
}
