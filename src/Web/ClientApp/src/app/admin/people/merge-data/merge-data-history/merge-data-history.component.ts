import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
import { DatePipe, formatDate, NgForOf, NgIf } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatIcon } from '@angular/material/icon';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { TranslatePipe } from '@ngx-translate/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  PaginatedListOfPersonMergeHistoryResponse,
  PersonMergeHistoryResponse,
} from '../../../../web-api-client';
import {
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
} from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { map, tap } from 'rxjs/operators';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import {
  MatDatepicker,
  MatDatepickerInput,
  MatDatepickerToggle,
} from '@angular/material/datepicker';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import {
  MatFormField,
  MatLabel,
  MatSuffix,
} from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatOption } from '@angular/material/core';
import { MatSelect } from '@angular/material/select';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { GetMergeHistoryQuery } from '../../people.service';
import { AppConstants } from '../../../../core/constants/app.constants';

@Component({
  selector: 'app-merge-data-history',
  standalone: true,
  imports: [
    DatePipe,
    MatTableModule,
    MatIcon,
    MatIconButton,
    MatPaginator,
    TranslatePipe,
    FormsModule,
    MatButton,
    MatDatepicker,
    MatDatepickerInput,
    MatDatepickerToggle,
    MatDrawer,
    MatDrawerContainer,
    MatFormField,
    MatInput,
    MatLabel,
    MatSuffix,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    RouterLink,
  ],
  templateUrl: './merge-data-history.component.html',
  styleUrl: './merge-data-history.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MergeDataHistoryComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  displayedColumns = [
    'date',
    'mergedPerson',
    'retainedPerson',
    'modifierName',
    'mergedPersonDetails',
  ];
  dataSource = signal<PersonMergeHistoryResponse[]>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  filterForm: FormGroup;
  isLoading = signal<boolean>(false);
  filterDrawerOpened = signal<boolean>(false);
  length = 100;
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;

  ngOnInit() {
    this.buildFilterForm();
    this.subscribeToFilter();
    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map(
          (data: any) =>
            data.paginatedList as PaginatedListOfPersonMergeHistoryResponse,
        ),
        tap((data) => {
          this.isLoading.set(true);
          this.dataSource.set(data.items);

          const queryParams = this.activatedRoute.snapshot.queryParams;
          this.patchQueryParams(
            Object.assign(new GetMergeHistoryQuery(), queryParams),
          );
          this.pageIndex = data.pageNumber - 1;
          this.length = data.totalCount;
          this.isLoading.set(false);
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  buildFilterForm() {
    this.filterForm = new FormGroup({
      socialCard: new FormControl(),
      oldSocialCard: new FormControl(),
      personFirstName: new FormControl(),
      personLastName: new FormControl(),
      userFirstName: new FormControl(),
      userLastName: new FormControl(),
      userEmail: new FormControl(),
      fromDate: new FormControl(),
      toDate: new FormControl(),
    });
  }

  clearFilters() {
    this.filterForm.reset();
  }

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        debounceTime(800),
        distinctUntilChanged(),
        tap((value) => {
          if (!!this.filterForm.get('fromDate')?.value) {
            value.fromDate = formatDate(
              this.filterForm.get('fromDate')?.value,
              'yyyy-MM-dd',
              'hy-AM',
            );
          }

          if (!!this.filterForm.get('toDate')?.value) {
            value.toDate = formatDate(
              this.filterForm.get('toDate')?.value,
              'yyyy-MM-dd',
              'hy-AM',
            );
          }

          this.router.navigate([], {
            relativeTo: this.activatedRoute,
            queryParams: value,
          });
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  onPageChange(event: PageEvent) {
    this.isLoading.set(true);
    this.pageIndex = event.pageIndex;
    this.pageSize = event.pageSize;

    // Update query params
    this.router.navigate([], {
      relativeTo: this.activatedRoute,
      queryParams: {
        pageNumber: this.pageIndex + 1,
        pageSize: this.pageSize,
      },
      queryParamsHandling: 'merge',
    });
    this.isLoading.set(false);
  }

  patchQueryParams(queryParams: GetMergeHistoryQuery) {
    if (!!this.checkQueryParams(queryParams)) {
      this.filterForm.patchValue(queryParams, { emitEvent: false });
      this.filterDrawerOpened.set(true);

      if (queryParams.fromDate) {
        this.filterForm
          .get('fromDate')
          .patchValue(new Date(queryParams.fromDate), { emitEvent: false });
      }

      if (queryParams.toDate) {
        this.filterForm
          .get('toDate')
          .patchValue(new Date(queryParams.toDate), { emitEvent: false });
      }
    }

    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  checkQueryParams(query: GetMergeHistoryQuery) {
    return (
      !!query.socialCard ||
      !!query.oldSocialCard ||
      !!query.personFirstName ||
      !!query.personLastName ||
      !!query.userFirstName ||
      !!query.userLastName ||
      !!query.userEmail ||
      !!query.fromDate ||
      !!query.toDate
    );
  }

  protected readonly ItemsPerPage = AppConstants.ItemsPerPages;
}
