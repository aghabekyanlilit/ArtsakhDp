import {Component, DestroyRef, inject, input, OnInit, signal} from '@angular/core';
import {MatFormField, MatFormFieldModule, MatLabel} from "@angular/material/form-field";
import {MatInput, MatInputModule} from "@angular/material/input";
import {NgFor, NgIf} from "@angular/common";
import {FormArray, FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {AddressFormComponent} from "../../../shared/address-form/address-form.component";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect, MatSelectModule} from "@angular/material/select";
import {
  BuildingType,
  CoOwnerResponse,
  CreateBuildingCommand,
  UpdateBuildingCommand
} from "../../../web-api-client";
import {MatButtonModule} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {MatCheckbox} from "@angular/material/checkbox";
import {MatDialog} from "@angular/material/dialog";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {CoOwnerDialogComponent} from "../../co-owner-dialog/co-owner-dialog.component";
import {LostPropertiesService} from "../../lost-properties.service";
import {catchError, map, switchMap, tap} from "rxjs/operators";
import {CoOwnerComponent} from "../../co-owner/co-owner.component";
import {filter, finalize, throwError} from "rxjs";
import {ActivatedRoute} from "@angular/router";
import {MatProgressSpinner} from "@angular/material/progress-spinner";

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
    CoOwnerComponent,
    MatProgressSpinner
  ],
  templateUrl: './building-upsert.component.html',
  styleUrl: './building-upsert.component.css'
})
export class BuildingUpsertComponent implements OnInit {
  readonly dialog = inject(MatDialog);
  readonly destroyRef = inject(DestroyRef);
  readonly route = inject(ActivatedRoute);
  readonly lostPropertiesService = inject(LostPropertiesService);
  formGroup: FormGroup;
  protected readonly BuildingType = BuildingType;
  coOwners = signal<CoOwnerResponse[]>([]);
  isLoading = signal(false);
  id: string;

  ngOnInit(): void {
    this.buildForm();
    this.route.params.pipe(
      takeUntilDestroyed(this.destroyRef),
      map(params => params["id"]),
      filter(res => !!res),
      tap(() => this.isLoading.set(true)),
      switchMap(id => this.lostPropertiesService.getBuildingById(id)),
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

  buildForm(): any {
    this.formGroup = new FormGroup({
      buildingType: new FormControl('', Validators.required),
      certificateNumber: new FormControl('', [Validators.required, Validators.maxLength(50)]),
      area: new FormControl(null, [Validators.required, Validators.min(1)]),
      hasCertificateFiles: new FormControl(false, Validators.required),
      coOwnerIds: new FormArray([]),
      registrationAddress: new FormGroup({
        republicId: new FormControl('', Validators.required),
        provinceId: new FormControl('', Validators.required),
        communityId: new FormControl('', Validators.required),
        streetAndNumber: new FormControl('', Validators.required)
      })
    });
  }

  onSubmit() {
    this.formGroup.markAllAsTouched();

    if(this.formGroup.invalid)
      return;

    this.isLoading.set(true)

    if(!!this.id){
      let command: UpdateBuildingCommand = Object.assign(this.formGroup.value, new UpdateBuildingCommand());
      command.coOwnerIds = this.coOwners().map(x => x.id);
      command.id = this.id;

      this.lostPropertiesService.updateBuilding(command).pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.isLoading.set(false)),
        catchError(res => {
          this.isLoading.set(false)
          return throwError(() => res.errors)
        })
      ).subscribe()
    }
    else{
      let command: CreateBuildingCommand = Object.assign(this.formGroup.value, new CreateBuildingCommand());
      command.coOwnerIds = this.coOwners().map(x => x.id);

      this.lostPropertiesService.createBuilding(command).pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.isLoading.set(false)),
        catchError(res => {
          this.isLoading.set(false)
          return throwError(() => res.errors)
        })
      ).subscribe()
    }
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
