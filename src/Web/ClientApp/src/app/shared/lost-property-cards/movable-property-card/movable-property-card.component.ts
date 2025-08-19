import {Component, Input} from '@angular/core';
import {MovablePropertyResponse, MovablePropertyType} from "../../../web-api-client";
import {CoOwnerComponent} from "../../../lost-properties/co-owner/co-owner.component";
import {MatIcon} from "@angular/material/icon";
import {MatCardModule} from "@angular/material/card";
import {MatMiniFabButton} from "@angular/material/button";
import {TranslatePipe} from "@ngx-translate/core";
import {RouterLink} from "@angular/router";

@Component({
  selector: 'app-movable-property-card',
  standalone: true,
  imports: [
    CoOwnerComponent,
    MatIcon,
    MatCardModule,
    MatMiniFabButton,
    TranslatePipe,
    RouterLink
  ],
  templateUrl: './movable-property-card.component.html',
  styleUrl: './movable-property-card.component.css'
})
export class MovablePropertyCardComponent {

  @Input() movableProperty!: MovablePropertyResponse;

  protected readonly MovablePropertyType = MovablePropertyType;
}
