import {Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {AddressFormComponent} from "../../../shared/address-form/address-form.component";
import {MatButton} from "@angular/material/button";
import {MatCheckbox} from "@angular/material/checkbox";
import {MatFormField, MatLabel} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {NgForOf, NgIf} from "@angular/common";
import {FormArray, FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {
  BuildingType,
  CoOwnerSearchResponse,
  CreateBuildingCommand, CreateLandCommand,
  LandType,
  UpdateBuildingCommand, UpdateLandCommand
} from "../../../web-api-client";
import {OrganizationType} from "../../../core/enums/OrganizationType";
import {CoOwnerComponent} from "../../co-owner/co-owner.component";
import {MatDialog} from "@angular/material/dialog";
import {ActivatedRoute} from "@angular/router";
import {LostPropertiesService} from "../../lost-properties.service";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {catchError, map, switchMap, tap} from "rxjs/operators";
import {filter, throwError} from "rxjs";
import {CoOwnerDialogComponent} from "../../co-owner-dialog/co-owner-dialog.component";

@Component({
  selector: 'app-land-upsert',
  standalone: true,
    imports: [
        AddressFormComponent,
        MatButton,
        MatCheckbox,
        MatFormField,
        MatIcon,
        MatInput,
        MatLabel,
        MatOption,
        MatSelect,
        NgForOf,
        NgIf,
        ReactiveFormsModule,
        TranslatePipe,
        CoOwnerComponent
    ],
  templateUrl: './land-upsert.component.html',
  styleUrl: './land-upsert.component.css'
})
export class LandUpsertComponent implements OnInit {
  readonly dialog = inject(MatDialog);
  readonly destroyRef = inject(DestroyRef);
  readonly route = inject(ActivatedRoute);
  readonly lostPropertiesService = inject(LostPropertiesService);
  coOwners = signal<CoOwnerSearchResponse[]>([]);
  isLoading = signal(false);
  landTypes = Object.keys(LandType).filter(key => !isNaN(Number(key)));
  protected readonly LandType = LandType;
  formGroup: FormGroup;
  id: string;

  ngOnInit(): void {
    this.buildForm();
    this.route.params.pipe(
      takeUntilDestroyed(this.destroyRef),
      map(params => params["id"]),
      filter(res => !!res),
      tap(() => this.isLoading.set(true)),
      switchMap(id => this.lostPropertiesService.getLandById(id)),
      tap(res => {
        this.id = res.id;
        this.formGroup.patchValue(res);
        this.registrationAddress.patchValue(res.address);
        this.coOwners.set(res.coOwners);
        this.isLoading.set(false)
      }),
      catchError(res => {
        this.isLoading.set(false)
        return throwError(() => res.errors)
      })
    ).subscribe();
  }

  buildForm(data?: any): any {
    this.formGroup = new FormGroup({
      landType: new FormControl<LandType>(null, Validators.required),
      certificateNumber: new FormControl('', Validators.required),
      area: new FormControl<number | null>(null, Validators.required),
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

    this.isLoading.set(true)

    if(!!this.id){
      let command: UpdateLandCommand = Object.assign(this.formGroup.value, new UpdateLandCommand());
      command.coOwnerIds = this.coOwners().map(x => x.id);
      command.id = this.id;

      this.lostPropertiesService.updateLand(command).pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.isLoading.set(false)),
        catchError(res => {
          this.isLoading.set(false)
          return throwError(() => res.errors)
        })
      ).subscribe()
    }
    else{
      let command: CreateLandCommand = Object.assign(this.formGroup.value, new CreateLandCommand());
      command.coOwnerIds = this.coOwners().map(x => x.id);

      this.lostPropertiesService.createLand(command).pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.isLoading.set(false)),
        catchError(res => {
          this.isLoading.set(false)
          return throwError(() => res.errors)
        })
      ).subscribe()
    }
  }

  get registrationAddress(): FormGroup {
    return this.formGroup.get('registrationAddress') as FormGroup;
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
}
