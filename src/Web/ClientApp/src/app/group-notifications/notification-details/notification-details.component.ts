import { Component, computed, DestroyRef, effect, inject, OnInit, signal } from '@angular/core';
import { GroupNotificationsService } from '../group-notifications.service';
import { ActivatedRoute, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, map, startWith, switchMap, tap } from 'rxjs/operators';
import { filter, finalize, of, throwError } from 'rxjs';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  NotificationResponse,
  NotificationSendingType,
  PaginatedListOfNotificationResponse,
  PaginatedListOfPersonForNotificationResponse,
  PersonForNotificationResponse,
  SendingState,
  VerificationStatus,
} from '../../web-api-client';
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
import { NotificationTranslatePipe } from '../../nav-menu/notification-bell/notification-translate.pipe';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';
import { delay } from 'rxjs';

@Component({
  selector: 'app-notification-details',
  standalone: true,
  imports: [
    NgIf,
    DatePipe,
    TranslatePipe,
    NgForOf,
    MatTableModule,
    MatIcon,
    MatPaginator,
    NotificationTranslatePipe,
    PageLoaderComponent,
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
  protected readonly sendingType = NotificationSendingType;
  protected readonly sendingTypeConfig: Record<NotificationSendingType, { icon: string; label: string }> = {
    [NotificationSendingType.Sms]: { icon: 'perm_phone_msg', label: 'notifications.Sms' },
    [NotificationSendingType.Email]: { icon: 'check_circle', label: 'notifications.Email' },
    [NotificationSendingType.InApp]: { icon: 'business_messages', label: 'notifications.InApp' },
  };
  isLoading = signal(false);
  notification = signal<NotificationResponse>(null);
  
  private langChange$ = this.translate.onLangChange.pipe(
    startWith({ lang: this.translate.currentLang })
  );
  private lang = toSignal(this.langChange$);

  safeNotificationDescription = computed(() => {
    this.lang(); // Track language changes
    const res = this.notification();
    if (!res) return null;
    const translatedBody = this.translateNotificationText(res.body, (res as any).params);
    return this.sanitizer.bypassSecurityTrustHtml(translatedBody);
  });

  progressStatusEnum = VerificationStatus;
  sendingStateEnum = SendingState;
  displayedColumns = [
    'fullname',
    'ssn',
    'birthdate',
    'registrationAddress',
    'phone',
    'email',
    'isPreverified',
    'deliveryStatus',
  ];
  dataSource = new MatTableDataSource<PersonForNotificationResponse>([]);
  length = 100; // total number of items
  pageSize = 5; // items per page
  pageIndex = 0;

  constructor() {
    effect(() => {
      this.lang(); // Track language
      const res = this.notification();
      if (res) {
        const transTitle = this.translateNotificationText(res.title, (res as any).params);
        this.breadcrumb.setPersonName(transTitle);
      }
    });
  }

  ngOnInit() {
    this.isLoading.set(true);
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
        }),
        switchMap((data) =>
          this.groupNotificationsService
            .getNotificationById(this.route.snapshot.params['id'])
            .pipe(
              map((res) => ({ data, res })),
              catchError((err) => {
                this.isLoading.set(false);
                return throwError(() => err.errors);
              }),
            ),
        ),
        tap(({ res }) => {
          this.notification.set(res);
        }),
        switchMap((combined) => {
          if (this.isLoading()) {
            return of(combined).pipe(
              delay(1000),
              tap(() => this.isLoading.set(false)),
            );
          }
          return of(combined);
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

  /** Resolves a JSON i18n key payload to a translated string. */
  private translateNotificationText(value: string | null | undefined, additionalParams?: Record<string, any>): string {
    if (!value) return '';

    let key = value.trim();
    let params: Record<string, any> = additionalParams || {};

    if (key.startsWith('{')) {
      try {
        const data = JSON.parse(key);
        key = data.Key ?? data.key ?? key;
        params = { ...params, ...(data.Params ?? data.params ?? {}) };
      } catch (e) {
        // Not valid JSON – fall through
      }
    }

    if (key) {
      let finalKey = key;
      const reason = params['reason'] ?? params['Reason'];
      if (!reason || reason === 'null') {
        const noReasonKey = key + 'NoReason';
        const translatedNoReason = this.translate.instant(noReasonKey);
        if (translatedNoReason !== noReasonKey) {
          finalKey = noReasonKey;
        }
      }
      return this.translate.instant(finalKey, params);
    }

    return value;
  }
}
