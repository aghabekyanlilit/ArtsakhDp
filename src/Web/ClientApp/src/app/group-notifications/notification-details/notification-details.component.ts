import {Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {GroupNotificationsService} from "../group-notifications.service";
import {ActivatedRoute, Router} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {catchError, map, switchMap, tap} from "rxjs/operators";
import {filter, finalize, throwError} from "rxjs";
import {
  NotificationResponse,
  PaginatedListOfNotificationResponse,
  PaginatedListOfPersonForNotificationResponse, PersonForNotificationResponse,
  VerificationStatus
} from "../../web-api-client";
import {MatProgressSpinner} from "@angular/material/progress-spinner";
import {DatePipe, NgForOf, NgIf} from "@angular/common";
import {DomSanitizer, SafeHtml} from "@angular/platform-browser";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {
  MatCell,
  MatCellDef,
  MatColumnDef,
  MatHeaderCell,
  MatHeaderRow, MatHeaderRowDef, MatRow, MatRowDef, MatTable,
  MatTableDataSource, MatTableModule
} from "@angular/material/table";
import {MatIcon} from "@angular/material/icon";
import {MatPaginator, PageEvent} from "@angular/material/paginator";
import {BreadcrumbService} from "../../shared/breadcrumb/breadcrumb.service";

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
    MatPaginator
  ],
  templateUrl: './notification-details.component.html',
  styleUrl: './notification-details.component.css',
  providers: [DatePipe]
})
export class NotificationDetailsComponent implements OnInit{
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
  displayedColumns = ['fullname', 'ssn', 'birthdate', 'registrationAddress', 'phone', 'email', 'isPreverified'];
  dataSource = new MatTableDataSource<PersonForNotificationResponse>([]);
  length = 100; // total number of items
  pageSize = 5; // items per page
  pageIndex = 0;

  ngOnInit() {
    this.route.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((data: any) => data.paginatedList as PaginatedListOfPersonForNotificationResponse),
      tap(data=>{
        if (!this.dataSource) {
          this.dataSource = new MatTableDataSource<NotificationResponse>(data.items);
        } else {
          this.dataSource.data = data.items;
        }

        const queryParams = this.route.snapshot.queryParams;
        this.pageSize = queryParams['pageSize'] || 5;
        this.pageIndex = data.pageNumber - 1;
        this.length = data.totalCount;
        this.isLoading.set(true);
      }),
      switchMap(() => this.groupNotificationsService.getNotificationById(this.route.snapshot.params['id'])),
      tap(res => {
        this.breadcrumb.setPersonName(res.title)
        this.notification.set(res);
        this.safeNotificationDescription = this.sanitizer.bypassSecurityTrustHtml(res.body);
        this.isLoading.set(false)
      }),
      catchError(res => {
        this.isLoading.set(false)
        return throwError(() => res.errors)
      })
    ).subscribe();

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
    if(!this.notification().userFilter)
      return [];

    const filters: string[] = [];
    let registrationAddress = this.notification().userFilter.registrationAddress;
    let residentialAddress = this.notification().userFilter.residentialAddress;
    let birthAddress = this.notification().userFilter.birthplaceAddress;
    let gender = this.notification().userFilter.gender;
    let status = this.notification().userFilter.status;
    let birthStart = this.notification().userFilter.birthdateStart;
    let birthEnd = this.notification().userFilter.birthdateEnd;

    if (!!registrationAddress && (!!registrationAddress.republicName || registrationAddress.provinceName
      || registrationAddress.communityName))
    {
      filters.push(`${this.translate.instant('lostProperties.registrationAddress')}:
      ${registrationAddress.republicName ?? ''}, ${registrationAddress.provinceName ?? ''},
      ${registrationAddress.communityName ?? ''}`);
    }

    if (!!residentialAddress && (!!residentialAddress.republicName || residentialAddress.provinceName
      || residentialAddress.communityName))
    {
      filters.push(`${this.translate.instant('lostProperties.residentialAddress')}:
      ${residentialAddress.republicName ?? ''}, ${residentialAddress.provinceName ?? ''},
      ${residentialAddress.communityName ?? ''}`);
    }

    if (!!birthAddress && (!!birthAddress.republicName || birthAddress.provinceName || birthAddress.communityName)) {
      filters.push(`${this.translate.instant('person.birthplace')}:
      ${birthAddress.republicName ?? ''}, ${birthAddress.provinceName ?? ''}, ${birthAddress.communityName ?? ''}`);
    }

    if (gender) {
      filters.push(`${this.translate.instant('person.gender')}:
      ${this.translate.instant(gender == 1 ? 'person.male' : 'person.female')}`);
    }

    if (status) {
      const statusKey = 'people.stages.' + this.progressStatusEnum[status];
      filters.push(`${this.translate.instant('person.status')}: ${this.translate.instant(statusKey)}`);
    }

    if (birthStart || birthEnd) {
      const startStr = birthStart ? this.datePipe.transform(birthStart, 'dd/MM-yyyy') : '';
      const endStr = birthEnd ? this.datePipe.transform(birthEnd, 'dd/MM-yyyy') : '';
      filters.push(`${this.translate.instant('notifications.birthRange')} ${startStr} - ${endStr}`);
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
        pageSize: this.pageSize
      },
      queryParamsHandling: 'merge' // merge with existing query params
    });
  }
}
