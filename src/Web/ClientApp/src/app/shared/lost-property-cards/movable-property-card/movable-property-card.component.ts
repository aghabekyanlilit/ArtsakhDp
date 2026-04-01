import { Component, inject, Input } from '@angular/core';
import { MovablePropertyResponse, MovablePropertyType } from "../../../web-api-client";
import { CoOwnerComponent } from "../../../lost-properties/co-owner/co-owner.component";
import { MatIcon } from "@angular/material/icon";
import { MatCardModule } from "@angular/material/card";
import { MatMiniFabButton } from "@angular/material/button";
import { MatTooltipModule } from "@angular/material/tooltip";
import { TranslatePipe } from "@ngx-translate/core";
import { ActivatedRoute, Router } from "@angular/router";
import { DatePipe, NgIf } from "@angular/common";
import { VerificationStatusComponent } from "../../verification-status/verification-status.component";
import { CertificateAvailabilityComponent } from "../../certificate-availability/certificate-availability.component";

@Component({
  selector: 'app-movable-property-card',
  standalone: true,
  imports: [
    CoOwnerComponent,
    MatIcon,
    MatCardModule,
    MatMiniFabButton,
    MatTooltipModule,
    TranslatePipe,
    NgIf,
    DatePipe,
    VerificationStatusComponent,
    CertificateAvailabilityComponent
  ],
  templateUrl: './movable-property-card.component.html',
  styleUrl: './movable-property-card.component.css'
})
export class MovablePropertyCardComponent {

  @Input() movableProperty!: MovablePropertyResponse;
  @Input() isAdmin: boolean = false;
  @Input() edit: boolean = false;
  @Input() ownerPersonId: string = null;
  @Input() isApprovedCustomer: boolean = false;

  protected readonly MovablePropertyType = MovablePropertyType;

  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);

  navigateToEdit(id: string) {
    const personId = this.movableProperty.owner?.id || this.ownerPersonId;
    this.isAdmin ?
      this.#router.navigate([`/admin/lost-properties/movable-properties/${id}/edit`], { relativeTo: this.#activatedRoute, queryParams: { personId }, queryParamsHandling: 'merge' }) :
      this.#router.navigate([`/lost-properties/movable-properties/${id}/edit`], { relativeTo: this.#activatedRoute, queryParams: { personId }, queryParamsHandling: 'merge' });
  }
}
