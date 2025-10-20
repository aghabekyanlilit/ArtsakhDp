import {Component, inject, Input} from '@angular/core';
import {CoOwnerResponse, MovablePropertyResponse, MovablePropertyType} from "../../../web-api-client";
import {CoOwnerComponent} from "../../../lost-properties/co-owner/co-owner.component";
import {MatIcon} from "@angular/material/icon";
import {MatCardModule} from "@angular/material/card";
import {MatMiniFabButton} from "@angular/material/button";
import {TranslatePipe} from "@ngx-translate/core";
import {ActivatedRoute, Router} from "@angular/router";
import {DatePipe, NgIf} from "@angular/common";
import {VerificationStatusComponent} from "../../verification-status/verification-status.component";

@Component({
  selector: 'app-movable-property-card',
  standalone: true,
  imports: [
    CoOwnerComponent,
    MatIcon,
    MatCardModule,
    MatMiniFabButton,
    TranslatePipe,
    NgIf,
    DatePipe,
    VerificationStatusComponent
  ],
  templateUrl: './movable-property-card.component.html',
  styleUrl: './movable-property-card.component.css'
})
export class MovablePropertyCardComponent {

  @Input() movableProperty!: MovablePropertyResponse;
  @Input() isAdmin: boolean = false;
  @Input() edit: boolean = false;

  protected readonly MovablePropertyType = MovablePropertyType;

  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);

  ownerAsCoOwner: CoOwnerResponse;

  ngOnInit(){
    this.ownerAsCoOwner = {
      id: 'owner',
      fullName: this.movableProperty.ownerFullName,
      socialCard: this.movableProperty.ownerSocialCard
    } as CoOwnerResponse;
  }

  navigateToEdit(id: string) {
    this.isAdmin ?
      this.#router.navigate([`/admin/lost-properties/movable-properties/${id}/edit`], {relativeTo: this.#activatedRoute}) :
      this.#router.navigate([`/lost-properties/movable-properties/${id}/edit`], {relativeTo: this.#activatedRoute});
  }
}
