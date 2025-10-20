import {Component, Input, inject} from '@angular/core';
import {CoOwnerComponent} from "../../../lost-properties/co-owner/co-owner.component";
import {MatMiniFabButton} from "@angular/material/button";
import {MatCard, MatCardContent, MatCardTitle} from "@angular/material/card";
import {MatIcon} from "@angular/material/icon";
import {TranslatePipe} from "@ngx-translate/core";
import {CoOwnerResponse, LegalPersonResponse, OrganizationType, VerificationStatus} from "../../../web-api-client";
import {ActivatedRoute, Router, RouterLink} from "@angular/router";
import { MatExpansionModule } from '@angular/material/expansion';
import { MatTabsModule, MatTabChangeEvent } from '@angular/material/tabs';
import { EmptyViewComponent } from "../../../shared/empty-view/empty-view.component";
import { BuildingsComponent } from "../../../lost-properties/buildings/buildings.component";
import { LandsComponent } from "../../../lost-properties/lands/lands.component";
import { MovablePropertiesComponent } from '../../../lost-properties/movable-properties/movable-properties.component';
import {DatePipe, NgIf} from "@angular/common";
import {VerificationStatusComponent} from "../../verification-status/verification-status.component";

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
    TranslatePipe,
    RouterLink,
    NgIf,
    DatePipe,
    MatExpansionModule,
    MatTabsModule,
    EmptyViewComponent,
    BuildingsComponent,
    LandsComponent,
    MovablePropertiesComponent,
    VerificationStatusComponent
  ],
  templateUrl: './legal-entity-card.component.html',
  styleUrl: './legal-entity-card.component.css'
})
export class LegalEntityCardComponent {
  @Input() legalEntity!: LegalPersonResponse;
  @Input() isAdmin: boolean = false;
  @Input() edit: boolean = false;

  protected readonly OrganizationType = OrganizationType;

  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);

  propertiesPanelOpened = false;
  activeTabIndex = 0;

  ownerAsCoOwner: CoOwnerResponse;

  ngOnInit(){
    this.ownerAsCoOwner = {
      id: 'owner',
      fullName: this.legalEntity.ownerFullName,
      socialCard: this.legalEntity.ownerSocialCard,
      ownershipPercentage: this.legalEntity.ownershipPercentage
    } as CoOwnerResponse;
  }

  navigateToEdit(id: string) {
    this.isAdmin ?
      this.#router.navigate([`/admin/lost-properties/legal-entities/${id}/edit`], {relativeTo: this.#activatedRoute}) :
      this.#router.navigate([`/lost-properties/legal-entities/${id}/edit`], { relativeTo: this.#activatedRoute });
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
