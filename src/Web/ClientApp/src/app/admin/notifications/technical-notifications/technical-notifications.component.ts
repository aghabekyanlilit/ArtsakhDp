import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIcon } from '@angular/material/icon';
import { CreateTechnicalNoitificationComponent } from './create-technical-noitification/create-technical-noitification.component';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-technical-notifications',
  standalone: true,
  imports: [MatIcon, MatButton, TranslatePipe],
  templateUrl: './technical-notifications.component.html',
  styleUrl: './technical-notifications.component.css'
})
export class TechnicalNotificationsComponent {
  #dialog = inject(MatDialog);

  openCreateDianlog() {
    this.#dialog.open(CreateTechnicalNoitificationComponent, {
      disableClose: true,
      minWidth: '570px',
      height: 'auto',
    });
  }
}
