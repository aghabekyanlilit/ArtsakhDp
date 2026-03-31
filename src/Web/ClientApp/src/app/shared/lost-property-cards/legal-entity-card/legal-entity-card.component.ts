import { Component, Input, inject } from '@angular/core';
import { CoOwnerComponent } from '../../../lost-properties/co-owner/co-owner.component';
import { MatMiniFabButton } from '@angular/material/button';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatCard, MatCardContent, MatCardTitle } from '@angular/material/card';
import { MatIcon } from '@angular/material/icon';
import { TranslatePipe } from '@ngx-translate/core';
import {
  LegalPersonResponse,
  OrganizationType,
  VerificationStatus,
} from '../../../web-api-client';
import { ActivatedRoute, Router } from '@angular/router';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatTabsModule, MatTabChangeEvent } from '@angular/material/tabs';
import { BuildingsComponent } from '../../../lost-properties/buildings/buildings.component';
import { LandsComponent } from '../../../lost-properties/lands/lands.component';
import { MovablePropertiesComponent } from '../../../lost-properties/movable-properties/movable-properties.component';
import { DatePipe, NgIf } from '@angular/common';
import { VerificationStatusComponent } from '../../verification-status/verification-status.component';
import { CertificateAvailabilityComponent } from '../../certificate-availability/certificate-availability.component';

@Component({
  selector: 'app-legal-entity-card',
  standalone: true,
  imports: [
    CoOwnerComponent,
    MatCard,
    MatCardContent,
    MatCardTitle,
    MatIcon,
    MatMiniFabButton,
    MatTooltipModule,
    TranslatePipe,
    NgIf,
    DatePipe,
    MatExpansionModule,
    MatTabsModule,
    BuildingsComponent,
    LandsComponent,
    MovablePropertiesComponent,
    VerificationStatusComponent,
    CertificateAvailabilityComponent,
  ],
  templateUrl: './legal-entity-card.component.html',
  styleUrl: './legal-entity-card.component.css',
})
export class LegalEntityCardComponent {
  @Input() legalEntity!: LegalPersonResponse;
  @Input() isAdmin: boolean = false;
  @Input() edit: boolean = false;
  @Input() ownerPersonId: string = null;
  @Input() isApprovedCustomer: boolean = false;

  protected readonly OrganizationType = OrganizationType;

  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);

  propertiesPanelOpened = false;
  activeTabIndex = 0;

  navigateToEdit(id: string) {
    const personId = this.ownerPersonId;
    this.isAdmin
      ? this.#router.navigate(
        [`/admin/lost-properties/legalEntities/${id}/edit`],
        { relativeTo: this.#activatedRoute, queryParams: { personId }, queryParamsHandling: 'merge' },
      )
      : this.#router.navigate([`/lost-properties/legal-entities/${id}/edit`], {
        relativeTo: this.#activatedRoute, queryParams: { personId }, queryParamsHandling: 'merge'
      });
  }

  trackById(index: number, item: any): string {
    return item.id;
  }

  onPropertiesPanelOpened() {
    this.propertiesPanelOpened = true;
  }

  onTabChange(event: MatTabChangeEvent) {
    this.activeTabIndex = event.index;
  }

  protected readonly VerificationStatus = VerificationStatus;
}
