import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
import { DatePipe, formatDate, NgClass, NgTemplateOutlet } from '@angular/common';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatTableModule } from '@angular/material/table';
import {
  MatDatepicker,
  MatDatepickerInput,
  MatDatepickerToggle,
} from '@angular/material/datepicker';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import { MatFormField, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { OrphanedPersonResponse, PaginatedListOfCoOwnerResponse } from '../../../web-api-client';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { concatMap, map, switchMap, tap } from 'rxjs/operators';
import { MatTooltip } from '@angular/material/tooltip';
import { GetCoOwnersListQuery } from './co-owners-list.service';
import { EmptyViewComponent } from '../../../shared/empty-view/empty-view.component';
import { PageLoaderComponent } from '../../../shared/page-loader/page-loader.component';
import { delay, of } from 'rxjs';
import { AppConstants } from '../../../core/constants/app.constants';
import { FilterUtils } from '../../../core/utils/filter-utils';

@Component({
  selector: 'app-co-owners-list',
  standalone: true,
  imports: [
    DatePipe,
    MatButton,
    MatDatepicker,
    MatDatepickerInput,
    MatDatepickerToggle,
    MatDrawer,
    MatDrawerContainer,
    MatFormField,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatPaginator,
    MatSuffix,
    MatTableModule,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    RouterLink,
    MatTooltip,
    EmptyViewComponent,
    NgClass,
    PageLoaderComponent,
    NgTemplateOutlet,
  ],
  templateUrl: './co-owners-list.component.html',
  styleUrl: './co-owners-list.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CoOwnersListComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private translate = inject(TranslateService);
  displayedColumns = ['fullName', 'ssn', 'birthDate', 'actions'];
  dataSource = signal<OrphanedPersonResponse[]>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  filterForm: FormGroup;
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  isLoading = signal<boolean>(false);
  length = 100;
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;

  ngOnInit() {
    this.isLoading.set(true);
    this.buildFilterForm();
    this.subscribeToFilter();

    this.translate.onLangChange
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        concatMap((_) => {
          this.router.navigated = false;
          return this.router.navigate([], {
            queryParams: this.activatedRoute.snapshot.queryParams,
          });
        }),
      )
      .subscribe();

    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((data: any) => data.paginatedList as PaginatedListOfCoOwnerResponse),
        tap((data) => {
          this.dataSource.set(data.items);

          const queryParams = this.activatedRoute.snapshot.queryParams;
          this.patchQueryParams(Object.assign(new GetCoOwnersListQuery(), queryParams));
          this.pageIndex = data.pageNumber - 1;
          this.length = data.totalCount;
        }),
        switchMap((data) => {
          if (this.isLoading()) {
            return of(data).pipe(
              delay(1000),
              tap(() => this.isLoading.set(false)),
            );
          }
          return of(data);
        }),
      )
      .subscribe({
        error: () => this.isLoading.set(false),
      });
  }

  buildFilterForm() {
    this.filterForm = new FormGroup({
      firstName: new FormControl(),
      lastName: new FormControl(),
      middleName: new FormControl(),
      socialCard: new FormControl(),
      birthdateStart: new FormControl(),
      birthdateEnd: new FormControl(),
    });
  }

  onPageChange(event: PageEvent) {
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
  }

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        debounceTime(800),
        distinctUntilChanged(),
        tap((value) => {
          if (!!this.filterForm.get('birthdateStart')?.value) {
            value.birthdateStart = formatDate(
              this.filterForm.get('birthdateStart')?.value,
              'yyyy-MM-dd',
              'hy-AM',
            );
          }

          if (!!this.filterForm.get('birthdateEnd')?.value) {
            value.birthdateEnd = formatDate(
              this.filterForm.get('birthdateEnd')?.value,
              'yyyy-MM-dd',
              'hy-AM',
            );
          }

          this.router.navigate([], {
            relativeTo: this.activatedRoute,
            queryParams: value,
          });
        }),
      )
      .subscribe();
  }

  clearFilters() {
    this.filterForm.reset();
  }

  patchQueryParams(queryParams: GetCoOwnersListQuery) {
    if (!!this.checkQueryParams(queryParams)) {
      this.filterForm.patchValue(queryParams, { emitEvent: false });
      this.filterDrawerOpened.set(true);

      if (queryParams.birthdateStart) {
        this.filterForm
          .get('birthdateStart')
          .patchValue(new Date(queryParams.birthdateStart), { emitEvent: false });
      }

      if (queryParams.birthdateEnd) {
        this.filterForm
          .get('birthdateEnd')
          .patchValue(new Date(queryParams.birthdateEnd), { emitEvent: false });
      }
    }
    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));

    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  checkQueryParams(query: GetCoOwnersListQuery) {
    return (
      !!query.firstName ||
      !!query.lastName ||
      !!query.middleName ||
      !!query.socialCard ||
      !!query.birthdateStart ||
      query.birthdateEnd
    );
  }

  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
}
