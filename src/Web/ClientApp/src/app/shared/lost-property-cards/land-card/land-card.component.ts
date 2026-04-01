import { Component, inject, Input } from '@angular/core';
import { LandResponse, LandType } from '../../../web-api-client';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { TranslateModule } from '@ngx-translate/core';
import { MatIcon } from '@angular/material/icon';
import { CoOwnerComponent } from '../../../lost-properties/co-owner/co-owner.component';
import { MatMiniFabButton } from '@angular/material/button';
import { MatTooltipModule } from '@angular/material/tooltip';
import { NgIf } from '@angular/common';
import { VerificationStatusComponent } from '../../verification-status/verification-status.component';
import { CertificateAvailabilityComponent } from '../../certificate-availability/certificate-availability.component';

@Component({
  selector: 'app-land-card',
  standalone: true,
  imports: [
    MatCardModule,
    TranslateModule,
    MatIcon,
    CoOwnerComponent,
    MatMiniFabButton,
    MatTooltipModule,
    NgIf,
    VerificationStatusComponent,
    CertificateAvailabilityComponent,
  ],
  templateUrl: './land-card.component.html',
  styleUrl: './land-card.component.css',
})
export class LandCardComponent {
  @Input() land!: LandResponse;
  @Input() isAdmin: boolean = false;
  @Input() edit: boolean = false;
  @Input() ownerPersonId: string = null;
  @Input() isApprovedCustomer: boolean = false;

  protected readonly LandType = LandType;

  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);

  navigateToEdit(id: string) {
    const personId = this.ownerPersonId;
    this.isAdmin
      ? this.#router.navigate([`/admin/lost-properties/landPlots/${id}/edit`], {
          relativeTo: this.#activatedRoute,
          queryParams: { personId },
          queryParamsHandling: 'merge',
        })
      : this.#router.navigate([`/lost-properties/lands/${id}/edit`], {
          relativeTo: this.#activatedRoute,
          queryParams: { personId },
          queryParamsHandling: 'merge',
        });
  }
}
