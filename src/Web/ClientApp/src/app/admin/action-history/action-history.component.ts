import {Component, DestroyRef, inject, signal, ViewChild} from '@angular/core';
import {DatePipe, NgForOf, NgIf} from "@angular/common";
import {MatButton, MatIconButton} from "@angular/material/button";
import {
  MatTableModule
} from "@angular/material/table";
import {
    MatStartDate
} from "@angular/material/datepicker";
import {MatDrawer, MatDrawerContainer} from "@angular/material/sidenav";
import {MatError, MatFormField, MatLabel, MatSuffix} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {MatOption} from "@angular/material/core";
import {MatPaginator, PageEvent} from "@angular/material/paginator";
import {MatSelect} from "@angular/material/select";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {FormControl, FormGroup, ReactiveFormsModule} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {ActivatedRoute, Router} from "@angular/router";
import {
  ActionHistoryResponse, EntityType, HistoryEventType, OrganizationType,
  PaginatedListOfActionHistoryResponse
} from "../../web-api-client";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {debounceTime, distinctUntilChanged, finalize} from "rxjs";

@Component({
  selector: 'app-action-history',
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
    MatOption,
    MatPaginator,
    MatSelect,
    MatStartDate,
    MatSuffix,
    MatTableModule,
    NgForOf,
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe
  ],
  templateUrl: './action-history.component.html',
  styleUrl: './action-history.component.css'
})
export class ActionHistoryComponent {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  displayedColumns = ['entityType', 'eventType', 'targetDisplayName', 'performedBy', 'performedByRole',
    'performedAt'];
  dataSource = signal<ActionHistoryResponse[]>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  filterForm: FormGroup;
  filterDrawerOpened = signal<boolean>(false);
  isLoading = signal<boolean>(false);
  length = 100;
  pageSize = 5;
  pageIndex = 0;
  entityTypes = Object.keys(EntityType).filter(key => !isNaN(Number(key)));
  eventTypes = Object.keys(HistoryEventType).filter(key => !isNaN(Number(key)));

  ngOnInit() {
    this.filterForm = new FormGroup({
      entityType: new FormControl(),
      historyEventType: new FormControl()
    })

    this.subscribeToFilter();

    this.activatedRoute.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((data: any) => data.paginatedList as PaginatedListOfActionHistoryResponse),
      tap(data=>{
        this.isLoading.set(true);
        this.dataSource.set(data.items);
        this.pageSize = this.activatedRoute.snapshot.queryParams['pageSize'] || 5;
        this.pageIndex = data.pageNumber - 1;
        this.length = data.totalCount;
        this.isLoading.set(false);
      }),
      finalize(() => this.isLoading.set(false))
    ).subscribe();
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
        pageSize: this.pageSize
      },
      queryParamsHandling: 'merge'
    });
    this.isLoading.set(false);
  }

  subscribeToFilter(){
    this.filterForm.valueChanges.pipe(
      takeUntilDestroyed(this.destroyRef),
      debounceTime(800),
      distinctUntilChanged(),
      tap(value=>{
        this.router.navigate([], {
          relativeTo: this.activatedRoute,
          queryParams: value
        })
      }),
      finalize(() => this.isLoading.set(false))
    ).subscribe()
  }

  clearFilters() {
    this.filterForm.reset();
  }

  protected readonly EntityType = EntityType;
  protected readonly HistoryEventType = HistoryEventType;
  protected readonly OrganizationType = OrganizationType;
}
