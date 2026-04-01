import { Component, inject, Input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { BuildingResponse, BuildingType, VerificationStatus } from '../../../web-api-client';
import { MatMiniFabButton } from '@angular/material/button';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatIcon } from '@angular/material/icon';
import { CoOwnerComponent } from '../../../lost-properties/co-owner/co-owner.component';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { NgIf } from '@angular/common';
import { VerificationStatusComponent } from '../../verification-status/verification-status.component';
import { CertificateAvailabilityComponent } from '../../certificate-availability/certificate-availability.component';

@Component({
  selector: 'app-building-card',
  standalone: true,
  imports: [
    MatCardModule,
    MatMiniFabButton,
    MatTooltipModule,
    MatIcon,
    CoOwnerComponent,
    TranslatePipe,
    NgIf,
    VerificationStatusComponent,
    CertificateAvailabilityComponent,
  ],
  templateUrl: './building-card.component.html',
  styleUrl: './building-card.component.css',
})
export class BuildingCardComponent {
  @Input() building!: BuildingResponse;
  @Input() isAdmin: boolean = false;
  @Input() edit: boolean = false;
  @Input() ownerPersonId: string = null;
  @Input() hideAddButton: boolean = false;
  @Input() isApprovedCustomer: boolean = false;

  protected readonly BuildingType = BuildingType;

  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);

  navigateToEdit(id: string) {
    const personId = this.ownerPersonId;
    this.isAdmin
      ? this.#router.navigate([`/admin/lost-properties/buildings/${id}/edit`], {
          relativeTo: this.#activatedRoute,
          queryParams: { personId },
          queryParamsHandling: 'merge',
        })
      : this.#router.navigate([`/lost-properties/buildings/${id}/edit`], {
          relativeTo: this.#activatedRoute,
          queryParams: { personId },
          queryParamsHandling: 'merge',
        });
  }

  protected readonly VerificationStatus = VerificationStatus;
}
