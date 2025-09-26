import {Component, Input, inject} from '@angular/core';
import {CoOwnerComponent} from "../../../lost-properties/co-owner/co-owner.component";
import {MatMiniFabButton} from "@angular/material/button";
import {MatCard, MatCardContent, MatCardTitle} from "@angular/material/card";
import {MatIcon} from "@angular/material/icon";
import {TranslatePipe} from "@ngx-translate/core";
import {LegalPersonResponse, OrganizationType} from "../../../web-api-client";
import {ActivatedRoute, Router, RouterLink} from "@angular/router";
import {DatePipe, NgIf} from "@angular/common";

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
    DatePipe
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

  navigateToEdit(id: string) {
    this.isAdmin ?
      this.#router.navigate([`/admin/lost-properties/legal-entities/${id}/edit`], {relativeTo: this.#activatedRoute}) :
      this.#router.navigate([`/lost-properties/legal-entities/${id}/edit`], {relativeTo: this.#activatedRoute});
  }
}
