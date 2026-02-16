import { Component, inject } from '@angular/core';
import { NotificationStore } from '../../core/store/notification.store';
import { DatePipe } from '@angular/common';
import { MatIcon } from '@angular/material/icon';

@Component({
  selector: 'app-technical-noitification-popup',
  standalone: true,
  imports: [DatePipe, MatIcon],
  templateUrl: './technical-noitification-popup.component.html',
  styleUrl: './technical-noitification-popup.component.css'
})
export class TechnicalNoitificationPopupComponent {
  #store = inject(NotificationStore);
  notifications = this.#store.notificationsTec;
}
