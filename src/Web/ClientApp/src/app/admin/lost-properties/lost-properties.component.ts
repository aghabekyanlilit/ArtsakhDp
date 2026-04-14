import { Component, OnInit, signal } from '@angular/core';
import { MatTabLink, MatTabNav, MatTabNavPanel } from '@angular/material/tabs';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { NotificationSendingType } from '../../web-api-client';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatIcon } from '@angular/material/icon';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { TranslatePipe } from '@ngx-translate/core';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';
import { NgTemplateOutlet } from '@angular/common';
import { delay, of, tap } from 'rxjs';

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
    PageLoaderComponent,
    NgTemplateOutlet,
  ],
  templateUrl: './lost-properties.component.html',
  styleUrl: './lost-properties.component.css',
})
export class LostPropertiesComponent implements OnInit {
  isLoading = signal<boolean>(false);

  links = [
    { name: 'buildings', icon: 'domain' },
    { name: 'landPlots', icon: 'terrain' },
    { name: 'movableProperty', icon: 'local_shipping' },
    { name: 'legalEntities', icon: 'badge' },
  ];

  activeLink = this.links[0].name;
  protected readonly NotificationSendingType = NotificationSendingType;
  protected readonly sendingType = NotificationSendingType;

  ngOnInit() {
    this.isLoading.set(true);
    of(null)
      .pipe(
        delay(1000),
        tap(() => this.isLoading.set(false)),
      )
      .subscribe();
  }
}
