import {Component, Input} from '@angular/core';
import {BuildingResponse, LandResponse, LandType} from "../../../web-api-client";
import {RouterLink} from "@angular/router";
import {MatCardModule} from "@angular/material/card";
import {TranslateModule} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {CoOwnerComponent} from "../../../lost-properties/co-owner/co-owner.component";
import {MatMiniFabButton} from "@angular/material/button";

@Component({
  selector: 'app-land-card',
  standalone: true,
  imports: [
    RouterLink,
    MatCardModule,
    TranslateModule,
    MatIcon,
    CoOwnerComponent,
    MatMiniFabButton
  ],
  templateUrl: './land-card.component.html',
  styleUrl: './land-card.component.css'
})
export class LandCardComponent {

  @Input() land!: LandResponse;

  protected readonly LandType = LandType;
}
