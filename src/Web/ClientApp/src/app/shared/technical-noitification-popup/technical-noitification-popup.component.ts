import { Component, inject, signal } from '@angular/core';
import { NotificationStore } from '../../core/store/notification.store';
import { DatePipe } from '@angular/common';
import { MatIcon } from '@angular/material/icon';
import { MatBadge } from '@angular/material/badge';
import { MatButton } from '@angular/material/button';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-technical-noitification-popup',
  standalone: true,
  imports: [DatePipe, MatIcon, MatBadge, MatButton, TranslatePipe],
  templateUrl: './technical-noitification-popup.component.html',
  styleUrl: './technical-noitification-popup.component.scss',
})
export class TechnicalNoitificationPopupComponent {
  #store = inject(NotificationStore);
  notifications = this.#store.notificationsTec;

  readonly isOpen = signal(false);

  toggleOpen() {
    this.isOpen.update((v) => !v);
  }
}
