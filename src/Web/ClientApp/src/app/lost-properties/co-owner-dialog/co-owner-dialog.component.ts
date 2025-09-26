import {ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, Signal, signal} from '@angular/core';
import {MatButtonModule} from "@angular/material/button";
import {AsyncPipe, formatDate, NgIf} from "@angular/common";
import {FormControl, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import { TranslatePipe, TranslateService } from "@ngx-translate/core";
import {MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef} from "@angular/material/dialog";
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatInputModule} from "@angular/material/input";
import {MatAutocompleteModule} from "@angular/material/autocomplete";
import {LostPropertiesService} from "../lost-properties.service";
import {MatProgressSpinner} from "@angular/material/progress-spinner";
import {CoOwnerComponent} from "../co-owner/co-owner.component";
import {CoOwnerResponse} from '../../web-api-client';
import {MatDatepickerModule} from "@angular/material/datepicker";
import {provideNativeDateAdapter} from "@angular/material/core";
import {MatIcon} from "@angular/material/icon";
import {takeUntilDestroyed, toSignal} from "@angular/core/rxjs-interop";
import {filter, switchMap, tap} from "rxjs/operators";
import {Observable} from "rxjs";
import {CreateCoOwnerDialogComponent} from "../create-co-owner-dialog/create-co-owner-dialog.component";
import {LoaderComponent} from "../../shared/loader/loader.component";
import { SnackbarService } from "../../core/services/snackbar.service";

@Component({
  selector: 'app-co-owner-dialog',
  standalone: true,
  imports: [
    MatButtonModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatAutocompleteModule,
    AsyncPipe,
    NgIf,
    MatProgressSpinner,
    CoOwnerComponent,
    MatDatepickerModule,
    MatIcon,
    LoaderComponent
  ],
  templateUrl: './co-owner-dialog.component.html',
  styleUrl: './co-owner-dialog.component.css',
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class CoOwnerDialogComponent implements OnInit {
  private dialogRef = inject(MatDialogRef<CoOwnerDialogComponent>);
  private destroyRef = inject(DestroyRef);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  private lostPropertiesService = inject(LostPropertiesService);
  private dialog = inject(MatDialog);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);

  form: FormGroup;
  isLoading = signal(false);
  coOwners = signal<CoOwnerResponse[]>([]);
  searchedCoOwner = signal<boolean | null>(null);
  coOwnerErrorMessage = signal<string | null>(null);

  ngOnInit() {
    this.form = new FormGroup({
      socialCard: new FormControl('',
        [Validators.required, Validators.maxLength(10), Validators.minLength(10)]),
      birthdate: new FormControl('', Validators.required)
    })

    this.form.valueChanges.pipe(
      takeUntilDestroyed(this.destroyRef),
      filter(res => this.form.valid),
      tap(() => {
        this.isLoading.set(true);
        this.coOwnerErrorMessage.set(null);
      }),
      switchMap(res => this.lostPropertiesService.getCoOwnerBySSN(
        res.socialCard, formatDate(res.birthdate, 'yyyy-MM-dd', 'hy-AM'))),
      tap(res => {
        this.isLoading.set(false);

        if (res.failed) {
          this.coOwnerErrorMessage.set(this.#translate.instant(`serverErrors.coOwner.${res.error.code}`));
          this.searchedCoOwner.set(false);
          return;
        }

        const coOwner = res.value;

        const alreadyAdded = this.coOwners().some(c => c.id === coOwner.id);

        if (alreadyAdded) {
          this.searchedCoOwner.set(true);
          return;
        }

        this.coOwners.set([...this.coOwners(), coOwner]);
        this.searchedCoOwner.set(!!coOwner);
        this.coOwnerErrorMessage.set(null);
      })
    ).subscribe()
  }

  createCoOwner(){
    this.dialog.open(CreateCoOwnerDialogComponent, {
      data: this.form.value,
      autoFocus: false,
      minWidth: '60vw'
    }).afterClosed().pipe(
      takeUntilDestroyed(this.destroyRef),
      filter(res => !!res),
      tap(res=>{
        this.form.reset()
        this.coOwners.set([...this.coOwners(), res])
      })
    ).subscribe();
  }

  submit(){
    this.dialogRef.close(this.coOwners());
  }

  deleteCoOwner(idToRemove: string){
    this.coOwners.set(this.coOwners().filter(x => x.id !== idToRemove));
  }

  onNoClick(): void {
    this.dialogRef.close(false);
  }
}
