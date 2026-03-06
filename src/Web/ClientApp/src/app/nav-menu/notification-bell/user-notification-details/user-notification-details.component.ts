import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { DatePipe, NgIf } from '@angular/common';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { TranslatePipe } from '@ngx-translate/core';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { NotificationStore } from '../../../core/store/notification.store';
import { BreadcrumbService } from '../../../shared/breadcrumb/breadcrumb.service';

@Component({
  selector: 'app-user-notification-details',
  standalone: true,
  imports: [NgIf, DatePipe, TranslatePipe, MatIconModule, MatButtonModule],
  templateUrl: './user-notification-details.component.html',
  styleUrl: './user-notification-details.component.css',
})
export class UserNotificationDetailsComponent implements OnInit {
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private store = inject(NotificationStore);
  private breadcrumb = inject(BreadcrumbService);
  private sanitizer = inject(DomSanitizer);

  notification?: any;
  safeNotificationDescription?: SafeHtml;

  constructor() { }

  ngOnInit() {
    this.route.paramMap.subscribe(params => {
      const id = params.get('id');
      if (id) {
        const state = window.history.state;
        if (state && state['notification'] && state['notification'].id === id) {
          this.notification = state['notification'];
        } else {
          this.notification = this.store.notifications().find((n) => n.id === id);
        }

        if (this.notification && this.notification.body) {
          this.safeNotificationDescription = this.sanitizer.bypassSecurityTrustHtml(this.notification.body);
        }

        if (!this.notification) {
          this.router.navigate(['/']);
          return;
        }

        if (this.notification?.title) {
          this.breadcrumb.setPersonName(this.notification.title);
        }
      }
    });
  }

  goBack() {
    window.history.back();
  }
}
