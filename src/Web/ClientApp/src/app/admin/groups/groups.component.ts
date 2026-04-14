import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { DatePipe, NgClass } from '@angular/common';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatTableModule } from '@angular/material/table';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import { MatFormField, MatFormFieldModule, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput, MatInputModule } from '@angular/material/input';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ActivatedRoute, Router } from '@angular/router';
import {
  EmployeeGroupConversationResponse,
  PaginatedListOfEmployeeGroupConversationResponse,
  ConversationStatus,
} from '../../web-api-client';
import { MatDialog } from '@angular/material/dialog';
import { ConfirmDialogComponent } from '../../shared/confirm-dialog/confirm-dialog.component';
import { GroupParticipantsDialogComponent } from './group-participants-dialog/group-participants-dialog.component';
import { GroupsService } from './groups.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, map, switchMap, tap } from 'rxjs/operators';
import { debounceTime, delay, distinctUntilChanged, filter, finalize, of, throwError } from 'rxjs';
import { GetGroupsQuery } from './groups.service';
import { EmptyViewComponent } from '../../shared/empty-view/empty-view.component';
import { AppConstants } from '../../core/constants/app.constants';
import { FilterUtils } from '../../core/utils/filter-utils';
import { MatTooltip } from '@angular/material/tooltip';
import { SnackbarService } from '../../core/services/snackbar.service';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';

@Component({
  selector: 'app-groups',
  standalone: true,
  imports: [
    DatePipe,
    MatButton,
    MatDrawer,
    MatDrawerContainer,
    MatFormField,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatPaginator,
    MatTableModule,
    ReactiveFormsModule,
    TranslatePipe,
    EmptyViewComponent,
    MatFormFieldModule,
    MatInputModule,
    NgClass,
    MatTooltip,
    PageLoaderComponent,
  ],
  templateUrl: './groups.component.html',
  styleUrl: './groups.component.css',
  providers: [DatePipe],
})
export class GroupsComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private groupsService = inject(GroupsService);
  private dialog = inject(MatDialog);
  readonly #translate = inject(TranslateService);
  readonly #snackbar = inject(SnackbarService);

  displayedColumns = ['groupPhoto', 'name', 'membersCount', 'createdAt', 'status', 'actions'];
  dataSource = signal<EmployeeGroupConversationResponse[]>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  filterForm: FormGroup;
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  isLoading = signal<boolean>(false);
  length = 0;
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;

  protected readonly ConversationStatus = ConversationStatus;
  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;

  ngOnInit() {
    this.buildFilterForm();
    this.subscribeToFilter();

    this.isLoading.set(true);
    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((data: any) => data.paginatedList as PaginatedListOfEmployeeGroupConversationResponse),
        tap((data) => {
          this.dataSource.set(data.items);

          const queryParams = this.activatedRoute.snapshot.queryParams;
          this.patchQueryParams(Object.assign(new GetGroupsQuery(), queryParams));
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
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  buildFilterForm() {
    this.filterForm = new FormGroup({
      search: new FormControl(''),
    });
  }

  onPageChange(event: PageEvent) {
    this.isLoading.set(true);
    this.pageIndex = event.pageIndex;
    this.pageSize = event.pageSize;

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

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        debounceTime(800),
        distinctUntilChanged((prev, curr) => JSON.stringify(prev) === JSON.stringify(curr)),
        tap((value) => {
          const queryParams = { ...value };
          const currentParams = this.activatedRoute.snapshot.queryParams;

          const isSame = Object.keys(queryParams).every((key) => {
            return String(queryParams[key] || '') === String(currentParams[key] || '');
          });

          if (isSame) return;

          this.isLoading.set(true);
          this.router.navigate([], {
            relativeTo: this.activatedRoute,
            queryParams: {
              ...queryParams,
              pageNumber: 1,
            },
            queryParamsHandling: 'merge',
          });
        }),
      )
      .subscribe();
  }

  clearFilters() {
    this.filterForm.reset();
  }

  patchQueryParams(queryParams: GetGroupsQuery) {
    if (!!queryParams.search) {
      this.filterForm.patchValue({ search: queryParams.search }, { emitEvent: false });
      this.filterDrawerOpened.set(true);
    }
    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));
    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  toggleBlock(element: EmployeeGroupConversationResponse) {
    const isBlocked = element.status === ConversationStatus.Blocked;
    const message = isBlocked ? 'supportChat.confirmUnblockGroup' : 'supportChat.confirmBlockGroup';
    const translatedMessage = this.#translate.instant(message, { name: element.name });
    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      width: 'min-content',
      minWidth: '450px',
      disableClose: true,
      data: {
        message: translatedMessage,
        onConfirm: () =>
          (isBlocked
            ? this.groupsService.unblockGroup(element.id)
            : this.groupsService.blockGroup(element.id)
          ).pipe(
            catchError((err) => {
              this.#snackbar.error(this.#translate.instant('messages.actionFailed'));
              return throwError(() => err);
            }),
          ),
      },
    });

    dialogRef
      .afterClosed()
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.dataSource.update((items) => {
          const index = items.findIndex((i) => i.id === element.id);
          if (index !== -1) {
            items[index].status = isBlocked
              ? ConversationStatus.Active
              : ConversationStatus.Blocked;
          }
          return [...items];
        });
        this.#snackbar.success(this.#translate.instant('messages.actionSucceeded'));
      });
  }

  openParticipantsDialog(element: EmployeeGroupConversationResponse) {
    this.dialog.open(GroupParticipantsDialogComponent, {
      data: { conversationId: element.id },
    });
  }
}
