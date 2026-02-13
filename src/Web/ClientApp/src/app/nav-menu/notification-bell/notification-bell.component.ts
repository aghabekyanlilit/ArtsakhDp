import {
  AfterViewChecked,
  AfterViewInit,
  Component,
  ElementRef,
  inject,
  signal,
  ViewChild,
} from '@angular/core';
import { NotificationStore } from '../../core/store/notification.store';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { DatePipe } from '@angular/common';
import { MatIcon } from '@angular/material/icon';
import { MatBadge } from '@angular/material/badge';
import { MatIconButton } from '@angular/material/button';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { TranslatePipe } from '@ngx-translate/core';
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
  ],
  templateUrl: './notification-bell.component.html',
  styleUrl: './notification-bell.component.css',
})
export class NotificationBellComponent
  implements AfterViewInit, AfterViewChecked
{
  protected store = inject(NotificationStore);
  protected isOpen = signal(false);
  @ViewChild('scrollSentinel') scrollSentinel?: ElementRef<HTMLElement>;

  #observer?: IntersectionObserver;
  #observerInitialized = false;

  constructor() {
    this.store.loadPage(true);
  }

  ngAfterViewChecked() {
    if (!this.isOpen()) return;

    if (!this.scrollSentinel) return;

    if (this.#observerInitialized) return;

    this.initObserver();
  }

  private initObserver() {
    if (!this.scrollSentinel?.nativeElement) return;

    const container =
      this.scrollSentinel.nativeElement.closest('.menu-container');
    if (!container) return;

    this.#observer = new IntersectionObserver(
      ([entry]) => {
        if (!this.isOpen()) return;
        if (!entry.isIntersecting) return;

        if (!this.store.isLoading() && this.store.hasMore()) {
          this.store.loadPage();
        }
      },
      {
        root: container,
        threshold: 0.2,
      },
    );

    this.#observer.observe(this.scrollSentinel.nativeElement);
    this.#observerInitialized = true;
  }

  ngAfterViewInit() {
    this.#observer = new IntersectionObserver(
      (entries) => {
        const entry = entries[0];
        if (!entry.isIntersecting) return;

        if (!this.store.isLoading() && this.store.hasMore()) {
          this.store.loadPage();
        }
      },
      {
        root: this.scrollSentinel.nativeElement.closest('.menu-container'),
        threshold: 0.2,
      },
    );

    this.#observer.observe(this.scrollSentinel.nativeElement);

    /*    takeUntilDestroyed(this.destroyRef)(() => {
      this.observer?.disconnect();
    });*/
  }

  onTabChanged(index: number) {
    const type =
      index === 0 ? NotificationFilterType.Unread : NotificationFilterType.Read;

    this.store.setFilter(type);
  }

  protected readonly NotificationFilterType = NotificationFilterType;
}
