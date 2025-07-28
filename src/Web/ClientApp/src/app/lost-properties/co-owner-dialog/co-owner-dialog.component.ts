import {Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {MatButton, MatButtonModule} from "@angular/material/button";
import {AsyncPipe, NgIf} from "@angular/common";
import {FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {MAT_DIALOG_DATA, MatDialogModule, MatDialogRef} from "@angular/material/dialog";
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatInputModule} from "@angular/material/input";
import {MatAutocompleteModule} from "@angular/material/autocomplete";
import {debounceTime, distinctUntilChanged, filter, finalize, Observable, startWith, switchMap} from "rxjs";
import {map, tap} from "rxjs/operators";
import {LostPropertiesService} from "../lost-properties.service";
import {CoOwnerSearchResponse} from "../../web-api-client";
import {MatProgressSpinner} from "@angular/material/progress-spinner";
import {CoOwnerComponent} from "../co-owner/co-owner.component";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {OnlyNumbersInputDirective} from "../../shared/directives/only-numbers-input.directive";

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
    OnlyNumbersInputDirective
  ],
  templateUrl: './co-owner-dialog.component.html',
  styleUrl: './co-owner-dialog.component.css'
})
export class CoOwnerDialogComponent implements OnInit {
  readonly dialogRef = inject(MatDialogRef<CoOwnerDialogComponent>);
  readonly destroyRef = inject(DestroyRef);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  readonly lostPropertiesService = inject(LostPropertiesService);
  coOwnerControl = new FormControl(null);
  filteredOption!: CoOwnerSearchResponse;
  isLoading = signal(false);
  coOwners = signal<CoOwnerSearchResponse[]>([]);

  ngOnInit() {
    this.coOwnerControl.valueChanges.pipe(
      takeUntilDestroyed(this.destroyRef),
      debounceTime(500),
      distinctUntilChanged(),
      filter(value => !!value),
      tap(() => this.isLoading.set(true)),
      switchMap(res => this.lostPropertiesService.getCoOwnerBySSN(res)),
      tap(res => {
        this.filteredOption = res;
        this.isLoading.set(false)
      }),
      finalize(() => this.isLoading.set(false))
    ).subscribe();
  }

  onUserSelected(coOwner: CoOwnerSearchResponse): void {
    this.coOwners.set([...this.coOwners(), coOwner])
    this.coOwnerControl.reset();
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
