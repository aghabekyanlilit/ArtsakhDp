import {Component, Input} from '@angular/core';
import {CoOwnerComponent} from "../../../lost-properties/co-owner/co-owner.component";
import {MatMiniFabButton} from "@angular/material/button";
import {MatCard, MatCardContent, MatCardTitle} from "@angular/material/card";
import {MatIcon} from "@angular/material/icon";
import {TranslatePipe} from "@ngx-translate/core";
import {LegalPersonResponse, OrganizationType} from "../../../web-api-client";
import {RouterLink} from "@angular/router";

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
    RouterLink
  ],
  templateUrl: './legal-entity-card.component.html',
  styleUrl: './legal-entity-card.component.css'
})
export class LegalEntityCardComponent {
  @Input() legalEntity!: LegalPersonResponse;

  protected readonly OrganizationType = OrganizationType;
}
