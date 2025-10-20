import {Component, inject, Inject, Input} from '@angular/core';
import {MatCardModule} from "@angular/material/card";
import {
  BuildingResponse,
  BuildingType,
  CoOwnerResponse,
  LegalPersonResponse,
  VerificationStatus
} from "../../../web-api-client";
import {MatMiniFabButton} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {CoOwnerComponent} from "../../../lost-properties/co-owner/co-owner.component";
import {ActivatedRoute, Router, RouterLink} from "@angular/router";
import {TranslatePipe} from "@ngx-translate/core";
import {NgIf} from "@angular/common";
import {VerificationStatusComponent} from "../../verification-status/verification-status.component";
import {PropertyType} from "../../../admin/lost-properties/property-details-dialog/property-details-dialog.component";

@Component({
  selector: 'app-building-card',
  standalone: true,
  imports: [MatCardModule, MatMiniFabButton, MatIcon, CoOwnerComponent, RouterLink, TranslatePipe, NgIf, VerificationStatusComponent],
  templateUrl: './building-card.component.html',
  styleUrl: './building-card.component.css'
})
export class BuildingCardComponent {

  @Input() building!: BuildingResponse;
  @Input() isAdmin: boolean = false;
  @Input() edit: boolean = false;

  protected readonly BuildingType = BuildingType;

  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);

  ownerAsCoOwner: CoOwnerResponse;

  ngOnInit(){
    this.ownerAsCoOwner = {
      id: 'owner',
      fullName: this.building.ownerFullName,
      socialCard: this.building.ownerSocialCard
    } as CoOwnerResponse;
  }

  navigateToEdit(id: string) {
    this.isAdmin ?
      this.#router.navigate([`/admin/lost-properties/buildings/${id}/edit`], {relativeTo: this.#activatedRoute}) :
      this.#router.navigate([`/lost-properties/buildings/${id}/edit`], {relativeTo: this.#activatedRoute});
  }

  protected readonly VerificationStatus = VerificationStatus;
}
