import { Component } from '@angular/core';
import { MatTabLink, MatTabNav, MatTabNavPanel } from '@angular/material/tabs';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { NotificationSendingType } from '../../web-api-client';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatIcon } from '@angular/material/icon';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-lost-properties',
  standalone: true,
  imports: [
    RouterOutlet,
    MatTabNav,
    MatTabLink,
    MatTabNavPanel,
    RouterLink,
    FormsModule,
    MatIcon,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    RouterLinkActive,
  ],
  templateUrl: './lost-properties.component.html',
  styleUrl: './lost-properties.component.css',
})
export class LostPropertiesComponent {
  links = [
    { name: 'buildings', icon: 'domain' },
    { name: 'landPlots', icon: 'terrain' },
    { name: 'movableProperty', icon: 'local_shipping' },
    { name: 'legalEntities', icon: 'badge' },
  ];

  activeLink = this.links[0].name;
  protected readonly NotificationSendingType = NotificationSendingType;
  protected readonly sendingType = NotificationSendingType;
}
