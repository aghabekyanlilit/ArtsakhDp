import {Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {GroupNotificationsService} from "../group-notifications.service";
import {ActivatedRoute} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {catchError, map, switchMap, tap} from "rxjs/operators";
import {filter, throwError} from "rxjs";
import {NotificationResponse} from "../../web-api-client";
import {MatProgressSpinner} from "@angular/material/progress-spinner";
import {DatePipe, NgIf} from "@angular/common";
import {DomSanitizer, SafeHtml} from "@angular/platform-browser";

@Component({
  selector: 'app-notification-details',
  standalone: true,
  imports: [
    MatProgressSpinner,
    NgIf,
    DatePipe
  ],
  templateUrl: './notification-details.component.html',
  styleUrl: './notification-details.component.css'
})
export class NotificationDetailsComponent implements OnInit{
  private groupNotificationsService = inject(GroupNotificationsService);
  private destroyRef = inject(DestroyRef);
  private route = inject(ActivatedRoute);
  private sanitizer = inject(DomSanitizer);
  isLoading = signal(false);
  notification = signal<NotificationResponse>(null);
  safeNotificationDescription: SafeHtml;

  ngOnInit() {
    this.route.params.pipe(
      takeUntilDestroyed(this.destroyRef),
      map(params => params["id"]),
      filter(res => !!res),
      tap(() => this.isLoading.set(true)),
      switchMap(id => this.groupNotificationsService.getNotificationById(id)),
      tap(res => {
        this.notification.set(res);
        this.safeNotificationDescription = this.sanitizer.bypassSecurityTrustHtml(res.body);
        this.isLoading.set(false)
      }),
      catchError(res => {
        this.isLoading.set(false)
        return throwError(() => res.errors)
      })
    ).subscribe();
  }
}
