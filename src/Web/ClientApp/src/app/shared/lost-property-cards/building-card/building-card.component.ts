import {Component, Input} from '@angular/core';
import {MatCardModule} from "@angular/material/card";
import {BuildingResponse, BuildingType} from "../../../web-api-client";
import {MatMiniFabButton} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {CoOwnerComponent} from "../../../lost-properties/co-owner/co-owner.component";
import {RouterLink} from "@angular/router";
import {TranslatePipe} from "@ngx-translate/core";

@Component({
  selector: 'app-building-card',
  standalone: true,
  imports: [MatCardModule, MatMiniFabButton, MatIcon, CoOwnerComponent, RouterLink, TranslatePipe],
  templateUrl: './building-card.component.html',
  styleUrl: './building-card.component.css'
})
export class BuildingCardComponent {

  @Input() building!: BuildingResponse;

  protected readonly BuildingType = BuildingType;
}
