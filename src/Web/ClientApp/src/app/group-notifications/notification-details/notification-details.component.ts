import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { GroupNotificationsService } from '../group-notifications.service';
import { ActivatedRoute, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, map, switchMap, tap } from 'rxjs/operators';
import { filter, finalize, throwError } from 'rxjs';
import {
  NotificationResponse,
  PaginatedListOfNotificationResponse,
  PaginatedListOfPersonForNotificationResponse,
  PersonForNotificationResponse,
  VerificationStatus,
} from '../../web-api-client';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { DatePipe, NgForOf, NgIf } from '@angular/common';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import {
  MatCell,
  MatCellDef,
  MatColumnDef,
  MatHeaderCell,
  MatHeaderRow,
  MatHeaderRowDef,
  MatRow,
  MatRowDef,
  MatTable,
  MatTableDataSource,
  MatTableModule,
} from '@angular/material/table';
import { MatIcon } from '@angular/material/icon';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { BreadcrumbService } from '../../shared/breadcrumb/breadcrumb.service';

@Component({
  selector: 'app-notification-details',
  standalone: true,
  imports: [
    MatProgressSpinner,
    NgIf,
    DatePipe,
    TranslatePipe,
    NgForOf,
    MatTableModule,
    MatIcon,
    MatPaginator,
  ],
  templateUrl: './notification-details.component.html',
  styleUrl: './notification-details.component.css',
  providers: [DatePipe],
})
export class NotificationDetailsComponent implements OnInit {
  private groupNotificationsService = inject(GroupNotificationsService);
  readonly translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private sanitizer = inject(DomSanitizer);
  private breadcrumb = inject(BreadcrumbService);
  readonly datePipe = inject(DatePipe);
  isLoading = signal(false);
  notification = signal<NotificationResponse>(null);
  safeNotificationDescription: SafeHtml;
  progressStatusEnum = VerificationStatus;
  displayedColumns = [
    'fullname',
    'ssn',
    'birthdate',
    'registrationAddress',
    'phone',
    'email',
    'isPreverified',
  ];
  dataSource = new MatTableDataSource<PersonForNotificationResponse>([]);
  length = 100; // total number of items
  pageSize = 5; // items per page
  pageIndex = 0;

  constructor() {
    this.translate.onLangChange.pipe(takeUntilDestroyed()).subscribe(() => {
      const url = this.router.url;

      this.router.navigateByUrl('/', { skipLocationChange: true }).then(() => {
        this.router.navigateByUrl(url);
      });
    });
  }

  ngOnInit() {
    this.route.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map(
          (data: any) =>
            data.paginatedList as PaginatedListOfPersonForNotificationResponse,
        ),
        tap((data) => {
          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<NotificationResponse>(
              data.items,
            );
          } else {
            this.dataSource.data = data.items;
          }

          const queryParams = this.route.snapshot.queryParams;
          this.pageSize = queryParams['pageSize'] || 5;
          this.pageIndex = data.pageNumber - 1;
          this.length = data.totalCount;
          this.isLoading.set(true);
        }),
        switchMap(() =>
          this.groupNotificationsService.getNotificationById(
            this.route.snapshot.params['id'],
          ),
        ),
        tap((res) => {
          this.breadcrumb.setPersonName(res.title);
          this.notification.set(res);
          this.safeNotificationDescription =
            this.sanitizer.bypassSecurityTrustHtml(res.body);
          this.isLoading.set(false);
        }),
        catchError((res) => {
          this.isLoading.set(false);
          return throwError(() => res.errors);
        }),
      )
      .subscribe();

    // this.route.params.pipe(
    //   takeUntilDestroyed(this.destroyRef),
    //   map(params => params["id"]),
    //   filter(res => !!res),
    //   tap(() => this.isLoading.set(true)),
    //   switchMap(id => this.groupNotificationsService.getNotificationById(id)),
    //   tap(res => {
    //     this.notification.set(res);
    //     this.safeNotificationDescription = this.sanitizer.bypassSecurityTrustHtml(res.body);
    //     this.isLoading.set(false)
    //   }),
    //   catchError(res => {
    //     this.isLoading.set(false)
    //     return throwError(() => res.errors)
    //   })
    // ).subscribe();
  }

  visibleFilters(): string[] {
    const userFilter = this.notification()?.userFilter;
    if (!userFilter) return [];

    const filters: string[] = [];

    const formatAddress = (addr: any) => {
      if (!addr) return null;
      const parts = [
        addr.republicName,
        addr.provinceName,
        addr.communityName,
      ].filter((part) => !!part);

      return parts.length > 0 ? parts.join(', ') : null;
    };

    // 1. Registration Address
    const regAddr = formatAddress(userFilter.registrationAddress);
    if (regAddr) {
      filters.push(
        `${this.translate.instant('lostProperties.registrationAddress')}: ${regAddr}`,
      );
    }

    // 2. Residential Address
    const resAddr = formatAddress(userFilter.residentialAddress);
    if (resAddr) {
      filters.push(
        `${this.translate.instant('person.residentialAddress')}: ${resAddr}`,
      );
    }

    // 3. Birthplace Address
    const birthAddr = formatAddress(userFilter.birthplaceAddress);
    if (birthAddr) {
      filters.push(
        `${this.translate.instant('person.birthplace')}: ${birthAddr}`,
      );
    }

    // 4. Gender
    if (userFilter.gender) {
      const genderLabel = this.translate.instant(
        userFilter.gender === 1 ? 'person.male' : 'person.female',
      );
      filters.push(
        `${this.translate.instant('person.gender')}: ${genderLabel}`,
      );
    }

    // 5. Status
    if (userFilter.status) {
      const statusKey =
        'people.stages.' + this.progressStatusEnum[userFilter.status];
      filters.push(
        `${this.translate.instant('person.status')}: ${this.translate.instant(statusKey)}`,
      );
    }

    // 6. Birth Range
    if (userFilter.birthdateStart || userFilter.birthdateEnd) {
      const startStr = userFilter.birthdateStart
        ? this.datePipe.transform(userFilter.birthdateStart, 'dd/MM/yyyy')
        : '...';
      const endStr = userFilter.birthdateEnd
        ? this.datePipe.transform(userFilter.birthdateEnd, 'dd/MM/yyyy')
        : '...';
      filters.push(
        `${this.translate.instant('notifications.birthRange')}: ${startStr} - ${endStr}`,
      );
    }

    return filters;
  }

  onPageChange(event: PageEvent) {
    this.pageIndex = event.pageIndex;
    this.pageSize = event.pageSize;

    // Update query params
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        pageNumber: this.pageIndex + 1,
        pageSize: this.pageSize,
      },
      queryParamsHandling: 'merge', // merge with existing query params
    });
  }
}
