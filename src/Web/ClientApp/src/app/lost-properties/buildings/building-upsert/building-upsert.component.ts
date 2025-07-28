import {Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {MatFormField, MatFormFieldModule, MatLabel} from "@angular/material/form-field";
import {MatInput, MatInputModule} from "@angular/material/input";
import {NgFor, NgIf} from "@angular/common";
import {FormArray, FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {AddressFormComponent} from "../../../shared/address-form/address-form.component";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect, MatSelectModule} from "@angular/material/select";
import {BuildingType, CoOwnerSearchResponse, CreateBuildingCommand} from "../../../web-api-client";
import {MatButtonModule} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {MatCheckbox} from "@angular/material/checkbox";
import {MatDialog} from "@angular/material/dialog";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {CoOwnerDialogComponent} from "../../co-owner-dialog/co-owner-dialog.component";
import {LostPropertiesService} from "../../lost-properties.service";
import {tap} from "rxjs/operators";
import {CoOwnerComponent} from "../../co-owner/co-owner.component";
import {filter} from "rxjs";

@Component({
  selector: 'app-building-upsert',
  standalone: true,
  imports: [
    MatFormFieldModule,
    MatInputModule,
    NgIf,
    ReactiveFormsModule,
    TranslatePipe,
    AddressFormComponent,
    NgFor,
    MatSelectModule,
    MatButtonModule,
    MatIcon,
    MatCheckbox,
    CoOwnerComponent
  ],
  templateUrl: './building-upsert.component.html',
  styleUrl: './building-upsert.component.css'
})
export class BuildingUpsertComponent implements OnInit {
  readonly dialog = inject(MatDialog);
  readonly destroyRef = inject(DestroyRef);
  readonly lostPropertiesService = inject(LostPropertiesService);
  formGroup: FormGroup;
  buildingTypes = Object.keys(BuildingType).filter(key => !isNaN(Number(key)));
  protected readonly BuildingType = BuildingType;
  coOwners = signal<CoOwnerSearchResponse[]>([]);

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(data?: any): any {
    this.formGroup = new FormGroup({
      buildingType: new FormControl('', Validators.required),
      certificateNumber: new FormControl('', Validators.required),
      area: new FormControl('', Validators.required),
      hasCertificateFiles: new FormControl(false, Validators.required),
      coOwnerIds: new FormArray([]),
      registrationAddress: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
        streetAndNumber: new FormControl()
      })
    });
  }

  onSubmit() {
    if(this.formGroup.invalid)
      return;

    let command: CreateBuildingCommand = Object.assign(this.formGroup.value, new CreateBuildingCommand());
    command.coOwnerIds = this.coOwners().map(x => x.id);

    this.lostPropertiesService.createBuilding(command).pipe(
      takeUntilDestroyed(this.destroyRef)
    ).subscribe()
  }

  addCoOwner(){
    this.dialog.open(CoOwnerDialogComponent, {
      autoFocus: false,
      width: '50%'
    }).afterClosed().pipe(
      takeUntilDestroyed(this.destroyRef),
      filter(res => !!res),
      tap(res=>{
        this.coOwners.set([...this.coOwners(), ...res])
        console.log(this.coOwners())
      })
    ).subscribe();
  }

  deleteCoOwner(idToRemove: string){
    this.coOwners.set(this.coOwners().filter(x => x.id !== idToRemove));
  }

  get registrationAddress(): FormGroup {
    return this.formGroup.get('registrationAddress') as FormGroup;
  }
}
