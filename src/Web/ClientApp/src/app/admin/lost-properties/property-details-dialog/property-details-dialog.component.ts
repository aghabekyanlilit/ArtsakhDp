import {Component, inject} from '@angular/core';
import {
  BuildingResponse,
  BuildingType,
  LandResponse, LandType, LegalPersonResponse,
  MovablePropertyResponse, MovablePropertyType, OrganizationType
} from "../../../web-api-client";
import {MAT_DIALOG_DATA} from "@angular/material/dialog";
import {DatePipe, NgIf, NgTemplateOutlet} from "@angular/common";
import {TranslatePipe} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {CoOwnerComponent} from "../../../lost-properties/co-owner/co-owner.component";
import {
  CertificateAvailabilityComponent
} from "../../../shared/certificate-availability/certificate-availability.component";

export enum PropertyType {
  buildings,
  landPlots,
  movableProperty,
  legalEntities
}

export class PropertyDetails {
  propertyType: PropertyType;
  propertyData: BuildingResponse | LandResponse | MovablePropertyResponse | LegalPersonResponse
}

@Component({
  selector: 'app-property-details-dialog',
  standalone: true,
  imports: [
    NgTemplateOutlet,
    TranslatePipe,
    MatIcon,
    CoOwnerComponent,
    NgIf,
    DatePipe,
    CertificateAvailabilityComponent
  ],
  templateUrl: './property-details-dialog.component.html',
  styleUrl: './property-details-dialog.component.css'
})
export class PropertyDetailsDialogComponent {
  readonly data = inject<PropertyDetails>(MAT_DIALOG_DATA);
  protected readonly propertyType = PropertyType;
  protected readonly BuildingType = BuildingType;
  protected readonly LandType = LandType;
  protected readonly MovablePropertyType = MovablePropertyType;
  protected readonly OrganizationType = OrganizationType;
}
