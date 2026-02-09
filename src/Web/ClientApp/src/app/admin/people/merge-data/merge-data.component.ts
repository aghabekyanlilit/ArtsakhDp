import {
  Component,
  DestroyRef,
  inject,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import {
  FormControl,
  FormGroup,
  FormGroupDirective,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import {
  MatError,
  MatFormField,
  MatFormFieldModule,
  MatLabel,
} from '@angular/material/form-field';
import { MatInput, MatInputModule } from '@angular/material/input';
import { DatePipe, NgIf } from '@angular/common';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { MatIcon, MatIconModule } from '@angular/material/icon';
import {
  MatButton,
  MatButtonModule,
  MatIconButton,
} from '@angular/material/button';
import { PeopleService } from '../people.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize, tap } from 'rxjs/operators';
import {
  MergePeopleCommand,
  PersonSearchMinimalResponse,
} from '../../../web-api-client';
import { LoaderComponent } from '../../../shared/loader/loader.component';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-merge-data',
  standalone: true,
  imports: [
    TranslatePipe,
    FormsModule,
    MatFormField,
    MatInput,
    MatLabel,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    MatIcon,
    MatIconButton,
    MatFormFieldModule,
    MatInputModule,
    MatButton,
    NgIf,
    LoaderComponent,
    DatePipe,
    RouterLink,
  ],
  templateUrl: './merge-data.component.html',
  styleUrl: './merge-data.component.css',
})
export class MergeDataComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private peopleService = inject(PeopleService);
  firstForm: FormGroup;
  secondForm: FormGroup;
  isLoading = signal<boolean>(false);
  isFirstLoading = signal<boolean>(false);
  isSecondLoading = signal<boolean>(false);
  isFirstSubmitted = signal<boolean>(false);
  isSecondSubmitted = signal<boolean>(false);
  firstPersonResult = signal<PersonSearchMinimalResponse>(null);
  secondPersonResult = signal<PersonSearchMinimalResponse>(null);

  ngOnInit() {
    this.firstForm = new FormGroup({
      ssn: new FormControl('', [
        Validators.required,
        Validators.maxLength(10),
        Validators.minLength(10),
      ]),
    });

    this.secondForm = new FormGroup({
      ssn: new FormControl('', [
        Validators.required,
        Validators.maxLength(10),
        Validators.minLength(10),
      ]),
    });
  }

  searchFirstPerson() {
    this.firstForm.markAllAsTouched();
    if (this.firstForm.invalid) return;

    this.isFirstLoading.set(true);
    this.isFirstSubmitted.set(true);

    this.peopleService
      .getBySSN(this.firstForm.get('ssn').value)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          this.isFirstLoading.set(false);
          this.firstPersonResult.set(res);
        }),
      )
      .subscribe();
  }

  searchSecondPerson() {
    this.secondForm.markAllAsTouched();
    if (this.secondForm.invalid) return;

    this.isSecondLoading.set(true);
    this.isSecondSubmitted.set(true);

    this.peopleService
      .getBySSN(this.secondForm.get('ssn').value)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          this.secondPersonResult.set(res);
          this.isSecondLoading.set(false);
        }),
      )
      .subscribe();
  }

  removeFirstData() {
    this.firstForm.reset({ ssn: '' });
    this.firstForm.get('ssn').markAsPristine();
    this.firstForm.get('ssn').markAsUntouched();
    this.firstForm.get('ssn').updateValueAndValidity();
    this.firstPersonResult.set(null);
    this.isFirstSubmitted.set(false);
  }

  removeSecondData() {
    this.secondForm.reset({ ssn: '' });
    this.secondForm.get('ssn').markAsPristine();
    this.secondForm.get('ssn').markAsUntouched();
    this.secondForm.get('ssn').updateValueAndValidity();
    this.secondPersonResult.set(null);
    this.isSecondSubmitted.set(false);
  }
  @ViewChild(FormGroupDirective) formGroupDirective!: FormGroupDirective;
  mergeData() {
    if (!(this.firstPersonResult() && this.secondPersonResult())) {
      this.firstForm.markAllAsTouched();
      this.secondForm.markAllAsTouched();
      return;
    }

    this.isLoading.set(true);
    let command = new MergePeopleCommand();
    command.firstPersonId = this.firstPersonResult().id;
    command.secondPersonId = this.secondPersonResult().id;

    this.peopleService
      .mergePeople(command)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          this.removeFirstData();
          this.removeSecondData();
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }
}
