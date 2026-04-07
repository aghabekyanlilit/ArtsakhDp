import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { DatePipe, NgIf } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { TranslatePipe } from '@ngx-translate/core';
import { TranslateService } from '@ngx-translate/core';
import { NotificationTranslatePipe } from '../notification-translate.pipe';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { NotificationStore } from '../../../core/store/notification.store';
import { BreadcrumbService } from '../../../shared/breadcrumb/breadcrumb.service';

@Component({
  selector: 'app-user-notification-details',
  standalone: true,
  imports: [NgIf, DatePipe, TranslatePipe, MatIconModule, MatButtonModule, NotificationTranslatePipe],
  templateUrl: './user-notification-details.component.html',
  styleUrl: './user-notification-details.component.css',
})
export class UserNotificationDetailsComponent implements OnInit {
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private store = inject(NotificationStore);
  private breadcrumb = inject(BreadcrumbService);
  private sanitizer = inject(DomSanitizer);
  private translate = inject(TranslateService);

  private destroyRef = inject(DestroyRef);
  notification?: any;
  safeNotificationDescription?: SafeHtml;

  constructor() {
    this.translate.onLangChange.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.updateTranslations();
    });
  }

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

        if (!this.notification) {
          this.router.navigate(['/']);
          return;
        }

        this.updateTranslations();
      }
    });
  }

  private updateTranslations() {
    if (!this.notification) return;

    if (this.notification.body) {
      const translatedBody = this.translateNotificationText(this.notification.body, this.notification.params);
      this.safeNotificationDescription = this.sanitizer.bypassSecurityTrustHtml(translatedBody);
    }

    if (this.notification.title) {
      this.breadcrumb.setPersonName(this.translateNotificationText(this.notification.title, this.notification.params));
    }
  }

  goBack() {
    window.history.back();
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
