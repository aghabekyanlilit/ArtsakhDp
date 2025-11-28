import {ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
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
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {NgForOf, NgIf} from "@angular/common";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {TranslatePipe} from "@ngx-translate/core";
import {AddressesService} from "../../addresses.service";
import {
  CommunityDetailResponse, CommunityType, ContentRequest, CreateCommunityCommand, CreateProvinceCommand,
  Language,
  ProvinceDetailResponse,
  ProvinceResponse,
  RepublicResponse, UpdateCommunityCommand, UpdateProvinceCommand
} from "../../../../web-api-client";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {filter, map, switchMap, tap} from "rxjs/operators";
import {combineLatest, Observable, of, startWith} from "rxjs";
import {LoaderComponent} from "../../../../shared/loader/loader.component";
import {LanguageValidatorService} from "../../../../core/services/language-validator.service";
import {WhiteSpaceValidatorService} from "../../../../core/services/white-space-validator.service";

@Component({
  selector: 'app-community-upsert',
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
    MatOption,
    MatSelect,
    NgForOf,
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    LoaderComponent
  ],
  templateUrl: './community-upsert.component.html',
  styleUrl: './community-upsert.component.css'
})
export class CommunityUpsertComponent implements OnInit{
  private destroyRef = inject(DestroyRef);
  private addresses = inject(AddressesService);
  private dialogRef = inject(MatDialogRef<CommunityUpsertComponent>);
  private languageValidator = inject(LanguageValidatorService);
  private whiteSpace = inject(WhiteSpaceValidatorService);
  readonly data = inject<CommunityDetailResponse>(MAT_DIALOG_DATA);
  form: FormGroup;
  languages = Object.keys(Language).filter(key => !isNaN(Number(key)));
  sourceLanguage: Language;
  protected readonly language = Language;
  republics: RepublicResponse[] = [];
  provinces: ProvinceResponse[] =  [];
  communityType = CommunityType;
  isLoading = false;

  ngOnInit() {
    this.isLoading = true;
    this.buildForm();

    this.addresses.getRepublics(1, 1000).pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(res => {
        this.republics = res.items;
        this.isLoading = false;
      }),
      map(() => this.data),
      filter(res => !!this.data && !!this.data.id),
      tap(res => this.isLoading = true),
      switchMap(res => this.addresses.getProvincesByRepublic(res.republicId)),
      tap(res => {
        this.provinces = res;
        this.form.patchValue(this.data, {emitEvent: false})
        this.patchCommunityContents(this.data.communityContents)
        this.isLoading = false;
      })
    ).subscribe()

    this.form.get('republicId').valueChanges.pipe(
      takeUntilDestroyed(this.destroyRef),
      switchMap(res => this.addresses.getProvincesByRepublic(res)),
      tap(provinces => {
        this.provinces = provinces;
        this.form.get('provinceId').reset();
        this.isLoading = false;
      })
    ).subscribe()
  }

  buildForm(){
    this.form = new FormGroup({
      republicId: new FormControl('', Validators.required),
      provinceId: new FormControl('', Validators.required),
      communityType: new FormControl('', Validators.required),
      provinceContents: new FormArray([
        new FormGroup({
          name: new FormControl('',
            [Validators.required, this.whiteSpace.noWhitespaceValidator, this.languageValidator.getPattern(Language.Hy)]),
          language: new FormControl(Language.Hy)
        }),
        new FormGroup({
          name: new FormControl('',
            [Validators.required, this.whiteSpace.noWhitespaceValidator, this.languageValidator.getPattern(Language.Ru)]),
          language: new FormControl(Language.Ru)
        }),
        new FormGroup({
          name: new FormControl('',
            [Validators.required, this.whiteSpace.noWhitespaceValidator, this.languageValidator.getPattern(Language.En)]),
          language: new FormControl(Language.En)
        })
      ])
    })
  }

  submit(){
    if(this.form.invalid) return;

    this.isLoading = true;
    let command = !!this.data && !!this.data.id
      ? new UpdateCommunityCommand({ id: this.data.id})
      : new CreateCommunityCommand();
    command.communityContents = this.communityContents.value.map(x => new ContentRequest(x));
    command.provinceId = this.form.get('provinceId').value;
    command.communityType = this.form.get('communityType').value;

    let request$ = !!this.data && !!this.data.id
      ? this.addresses.updateCommunity(command) as Observable<any>
      : this.addresses.createCommunity(command)as Observable<any>;

    request$.pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(x=>{
        this.isLoading = false;
        this.dialogRef.close(true);
      })
    ).subscribe();
  }

  get communityContents(){
    return this.form.get('provinceContents') as FormArray
  }

  patchCommunityContents(communityContents: ContentRequest[]){
    this.communityContents.controls.forEach(ctrl => {
      const lang = ctrl.get('language')?.value;
      const content = communityContents?.find(c => c.language === lang);

      if (content) {
        ctrl.patchValue({
          name: content.name
        });
      }
    });
  }
}
