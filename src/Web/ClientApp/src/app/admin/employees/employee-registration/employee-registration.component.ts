import {Component, inject, OnInit, signal, ViewEncapsulation} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {
  FormArray,
  FormBuilder,
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators
} from "@angular/forms";
import {MatButtonModule} from "@angular/material/button";
import {MatFormFieldModule, MatSuffix} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {MatSelectModule} from "@angular/material/select";
import {NgFor, NgIf} from "@angular/common";
import {CountryISO, NgxIntlTelInputModule, PhoneNumberFormat, SearchCountryField} from "ngx-intl-tel-input";
import {MatIcon} from "@angular/material/icon";
import {MatTooltip} from "@angular/material/tooltip";
import {PhoneInputComponent} from "../../../shared/phone-input/phone-input.component";
import {
  ActionType,
  InformationActionPermissionDto,
  InformationType,
  RegisterEmployeeCommand
} from "../../../auth-api-client";
import {MatDatepickerModule} from "@angular/material/datepicker";
import {MatCheckbox} from "@angular/material/checkbox";
import {animate, style, transition, trigger} from "@angular/animations";
import {EmployeesService} from "../employees.service";
import {EMPTY, Subject, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {Language} from "../../../web-api-client";
import {Role} from "../../../core/enums/role.enum";
import {ActivatedRoute, Router} from "@angular/router";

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
    MatCheckbox
  ],
  templateUrl: './employee-registration.component.html',
  styleUrl: './employee-registration.component.css',
  encapsulation: ViewEncapsulation.None,
  animations: [
    trigger('fadeInOut', [
      transition(':enter', [style({opacity: 0}), animate('300ms ease-in', style({opacity: 1}))]),
      transition(':leave', [animate('200ms ease-out', style({opacity: 0}))]),
    ])
  ]
})
export class EmployeeRegistrationComponent implements OnInit {
  formGroup: FormGroup;
  private _onDestroy = new Subject<void>();
  #activatedRoute = inject(ActivatedRoute);

  constructor(
    private _fb: FormBuilder,
    private _employees: EmployeesService,
    private _router: Router
  ) {
  }

  oldPermissions: FormGroup[] = [];

  ngOnInit(): void {
    this.buildForm();
    this.formGroup.get('role')!.valueChanges.subscribe(value => {
      if (value === Role.Viewer) {
        // Keep old permissions
        this.oldPermissions = this.permissions.controls.map(ctrl => this.buildPermissionGroup(ctrl.value));
        // Clear permissions and remove validator
        this.permissions.clear();
        this.permissions!.clearValidators();
      } else {
        if (this.permissions.length === 0 && this.oldPermissions.length) {
          this.oldPermissions.forEach(ctrl => this.permissions.push(ctrl));
        }
        this.permissions!.setValidators([Validators.required]);
      }
      this.permissions!.updateValueAndValidity();
    });
  }

  buildForm(data?: any): any {
    this.formGroup = this._fb.group({
      firstname: ['', Validators.required],
      lastname: ['', Validators.required],
      middlename: ['', Validators.required],
      role: ['', Validators.required],
      isLocalCitizen: [true],
      socialCard: [''],
      birthdate: [new Date()],
      language: [this.language.En],
      phoneNumber: [],
      email: ['', Validators.required],
      password: ['', Validators.required],
      permissions: new FormArray([
        new FormGroup(
          {
            informationType: new FormControl(null),
            actionTypes: new FormControl(null)
            //In case it's necessary to disable ActionType until InformationType is selected.
            //actionType: new FormControl({ value: null, disabled: true }, Validators.required)
          }
        )
      ])
    })
  }

  get permissions(): FormArray {
    return this.formGroup.get('permissions') as FormArray;
  }

// Helper to build a new permission group or clone from values
  buildPermissionGroup(value?: any): FormGroup {
    return new FormGroup({
      informationType: new FormControl(value?.informationType ?? null),
      actionTypes: new FormControl(value?.actionTypes ?? null)
    });
  }

  addPermission() {
    let group = new FormGroup({
      informationType: new FormControl(null, Validators.required),
      actionTypes: new FormControl(null, Validators.required)
    });
    // Subscribe to firstSelect changes
    group.get('informationType')!.valueChanges.subscribe(value => {
      const second = group.get('actionTypes');
      if (value !== null && value !== undefined && value !== 0) {
        second!.enable({emitEvent: false});
      } else {
        second!.disable({emitEvent: false});
        second!.reset();
      }
    });
    this.permissions.push(group)
  }

  removeAction(index: number) {
    if (this.permissions.controls.length > 1) {
      this.permissions.removeAt(index); // Remove field from the array
    }
  }

  hide = signal(true);

  clickEvent(event: MouseEvent) {
    this.hide.set(!this.hide());
    event.stopPropagation();
  }

  separateDialCode = false;
  SearchCountryField = SearchCountryField;
  CountryISO = CountryISO;
  PhoneNumberFormat = PhoneNumberFormat;
  preferredCountries: CountryISO[] = [CountryISO.Armenia, CountryISO.Russia];

  language = Language;
  languages = Object.keys(Language).filter(key => !isNaN(Number(key)));
  roles = Object.values(Role);

  informationType = InformationType;
  informationTypes = Object.keys(InformationType)
    .filter(key => !isNaN(Number(key)))          // Get numeric keys
    .map(key => Number(key))
    .filter(value => value !== InformationType.None); // Exclude `None`
  actionType = ActionType;
  actionTypes = Object.keys(ActionType)
    .filter(key => !isNaN(Number(key)))         // Get numeric keys
    .map(key => Number(key))
    .filter(value => value !== ActionType.None);// Exclude `None`

  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }
    const phoneData = this.formGroup.get('phoneNumber').value;

    let command = new RegisterEmployeeCommand();
    command.firstname = this.formGroup.get('firstname').value;
    command.lastname = this.formGroup.get('lastname').value;
    command.middlename = this.formGroup.get('middlename').value;
    command.email = this.formGroup.get('email').value;

    command.countryCode = phoneData.dialCode;
    command.phoneNumber = phoneData.e164Number.replace(phoneData.dialCode, "");

    command.language = +this.formGroup.get('language').value;
    command.birthdate = this.formGroup.get('birthdate').value;
    command.isLocalCitizen = this.formGroup.get('isLocalCitizen').value;
    command.socialCard = this.formGroup.get('socialCard').value;
    command.role = this.formGroup.get('role').value;
    command.password = this.formGroup.get('password').value;
    command.permissions = [];
    this.permissions.controls.forEach(control => {
      let newPermission = new InformationActionPermissionDto();
      newPermission.informationType = control.get('informationType').value;
      newPermission.actionTypes = control.get('actionTypes').value;
      command.permissions.push(newPermission)
    });

    this._employees.create(command).pipe(
      takeUntil(this._onDestroy),
      tap(x => {
        this._router.navigate(['../'], {relativeTo: this.#activatedRoute})
      }),
      catchError(x => {
        return EMPTY;
      })
    ).subscribe();
  }

  getAvailableInformationTypes(currentIndex: number): number[] {
    const selected = this.permissions.controls
      .map((group, i) => i !== currentIndex ? group.get('informationType')?.value : null)
      .filter(v => v !== null && v !== undefined);
    return this.informationTypes
      .map(Number)
      .filter(type => !selected.includes(type));
  }

  getAvailableActionTypes(group: any): number[] {
    const selectedInfoType = group.get('informationType')?.value;
    if (selectedInfoType === this.informationType.FamilyMember) {
      return [this.actionType.Edit];
    }
    return this.actionTypes.map(Number); // return all action types
  }

  canAddMorePermissions(): boolean {
    const selectedTypes = this.permissions.controls
      .map(control => control.get('informationType')?.value)
      .filter(value => value !== null && value !== undefined);
    return selectedTypes.length < this.informationTypes.length;
  }

  protected readonly Role = Role;
}
