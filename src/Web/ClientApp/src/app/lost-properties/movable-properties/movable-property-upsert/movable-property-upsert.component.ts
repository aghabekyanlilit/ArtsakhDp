import {Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {AddressFormComponent} from "../../../shared/address-form/address-form.component";
import {MatButton} from "@angular/material/button";
import {MatCheckbox} from "@angular/material/checkbox";
import {MatError, MatFormField, MatLabel, MatSuffix} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {NgForOf, NgIf} from "@angular/common";
import {FormArray, FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {
  CoOwnerResponse,
  CreateLandCommand, CreateMovablePropertyCommand,
  LandType,
  MovablePropertyType,
  UpdateLandCommand, UpdateMovablePropertyCommand
} from "../../../web-api-client";
import {MatDatepicker, MatDatepickerInput, MatDatepickerToggle} from "@angular/material/datepicker";
import {MatDialog} from "@angular/material/dialog";
import {ActivatedRoute} from "@angular/router";
import {LostPropertiesService} from "../../lost-properties.service";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {catchError, map, switchMap, tap} from "rxjs/operators";
import {filter, throwError} from "rxjs";
import {CoOwnerDialogComponent} from "../../co-owner-dialog/co-owner-dialog.component";
import {CoOwnerComponent} from "../../co-owner/co-owner.component";
import {MatProgressSpinner} from "@angular/material/progress-spinner";

@Component({
  selector: 'app-movable-property-upsert',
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
    MatDatepicker,
    MatDatepickerInput,
    MatDatepickerToggle,
    MatSuffix,
    CoOwnerComponent,
    MatProgressSpinner,
    MatError
  ],
  templateUrl: './movable-property-upsert.component.html',
  styleUrl: './movable-property-upsert.component.css'
})
export class MovablePropertyUpsertComponent implements OnInit {
  readonly dialog = inject(MatDialog);
  readonly destroyRef = inject(DestroyRef);
  readonly route = inject(ActivatedRoute);
  readonly lostPropertiesService = inject(LostPropertiesService);
  coOwners = signal<CoOwnerResponse[]>([]);
  isLoading = signal(false);
  movablePropertyTypes = Object.keys(MovablePropertyType).filter(key => !isNaN(Number(key)));
  protected readonly MovablePropertyType = MovablePropertyType;
  formGroup: FormGroup;
  id: string;

  ngOnInit(): void {
    this.buildForm();
    this.route.params.pipe(
      takeUntilDestroyed(this.destroyRef),
      map(params => params["id"]),
      filter(res => !!res),
      tap(() => this.isLoading.set(true)),
      switchMap(id => this.lostPropertiesService.getMovablePropertyById(id)),
      tap(res => {
        this.id = res.id;
        this.formGroup.patchValue(res);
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
      type: new FormControl(null, Validators.required),
      brand: new FormControl(null, Validators.required),
      bodyType: new FormControl(null, Validators.required),
      releaseDate: new FormControl(null, Validators.required),
      vinCode: new FormControl('', Validators.required),
      registrationNumber: new FormControl('', Validators.required),
      hasCertificateFiles: new FormControl(false),
      hasTechnicalPassportFiles: new FormControl(false)
    });
  }

  onSubmit() {
    this.formGroup.markAllAsTouched()

    if(this.formGroup.invalid)
      return;

    this.isLoading.set(true)

    if(!!this.id){
      let command: UpdateMovablePropertyCommand = Object.assign(this.formGroup.value, new UpdateMovablePropertyCommand());
      command.coOwnerIds = this.coOwners().map(x => x.id);
      command.id = this.id;

      this.lostPropertiesService.updateMovableProperty(command).pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.isLoading.set(false)),
        catchError(res => {
          this.isLoading.set(false)
          return throwError(() => res.errors)
        })
      ).subscribe()
    }
    else{
      let command: CreateMovablePropertyCommand = Object.assign(this.formGroup.value, new CreateMovablePropertyCommand());
      command.coOwnerIds = this.coOwners().map(x => x.id);

      this.lostPropertiesService.createMovableProperty(command).pipe(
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
}
