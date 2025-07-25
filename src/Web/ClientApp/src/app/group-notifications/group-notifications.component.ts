import {Component, signal} from '@angular/core';
import {MatDrawer, MatDrawerContainer} from "@angular/material/sidenav";

@Component({
  selector: 'app-group-notifications',
  standalone: true,
  imports: [
    MatDrawer,
    MatDrawerContainer
  ],
  templateUrl: './group-notifications.component.html',
  styleUrl: './group-notifications.component.css'
})
export class GroupNotificationsComponent {
  filterDrawerOpened = signal<boolean>(false);
}
