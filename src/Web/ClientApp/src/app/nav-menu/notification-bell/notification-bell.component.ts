import { Component, ElementRef, inject, signal, ViewChild } from '@angular/core';
import { NotificationStore } from '../../core/store/notification.store';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { DatePipe } from '@angular/common';
import { MatIcon } from '@angular/material/icon';
import { MatBadge } from '@angular/material/badge';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { NotificationTranslatePipe } from './notification-translate.pipe';
import { NotificationFilterType } from '../../web-api-client';
import { MatTab, MatTabGroup } from '@angular/material/tabs';
@Component({
  selector: 'app-notification-bell',
  standalone: true,
  imports: [
    MatProgressSpinner,
    DatePipe,
    MatIcon,
    MatBadge,
    MatIconButton,
    MatMenuItem,
    MatMenu,
    MatMenuTrigger,
    TranslatePipe,
    MatTabGroup,
    MatTab,
    MatButton,
    NotificationTranslatePipe,
  ],
  templateUrl: './notification-bell.component.html',
  styleUrl: './notification-bell.component.css',
})
export class NotificationBellComponent {
  protected store = inject(NotificationStore);
  protected router = inject(Router);
  protected isOpen = signal(false);
  @ViewChild('menuTrigger') menuTrigger?: MatMenuTrigger;
  @ViewChild('scrollSentinel') scrollSentinel?: ElementRef<HTMLElement>;
  #observer?: IntersectionObserver;
  #observerInitialized = false;

  onMenuOpened() {
    this.isOpen.set(true);

    if (this.store.notifications().length === 0) {
      this.store.loadPage(true);
    }

    setTimeout(() => {
      this.initObserver();
    }, 100);
  }

  private initObserver() {
    if (!this.scrollSentinel?.nativeElement) return;
    if (this.#observerInitialized) return;

    this.#observer = new IntersectionObserver(
      ([entry]) => {
        if (!this.isOpen()) return;
        if (!entry.isIntersecting) return;
        if (!this.store.isLoading() && this.store.hasMore()) {
          this.store.loadPage();
        }
      },
      { root: null, rootMargin: '100px 0px', threshold: 0 },
    );
    this.#observer.observe(this.scrollSentinel.nativeElement);
    this.#observerInitialized = true;
  }

  onMenuClosed() {
    this.isOpen.set(false);
    if (this.#observer) {
      this.#observer.disconnect();
      this.#observer = undefined;
    }
    this.#observerInitialized = false;
  }

  markAsReadAndKeepOpen(item: any, event: Event) {
    event.stopPropagation();
    this.store.markAsRead(item.id);
  }

  navigateToDetails(item: any, event: Event) {
    event.stopPropagation();
    this.store.markAsRead(item.id);
    this.menuTrigger?.closeMenu();
    this.router.navigate(['/notification-details', item.id], { state: { notification: item } });
  }

  onTabChanged(index: number) {
    const type = index === 0 ? NotificationFilterType.All : NotificationFilterType.Unread;
    this.store.setFilter(type);
  }

  protected readonly NotificationFilterType = NotificationFilterType;
}
