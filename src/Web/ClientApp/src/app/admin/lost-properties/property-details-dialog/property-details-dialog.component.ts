import {Component, inject} from '@angular/core';
import {
  BuildingInfoResponse,
  BuildingResponse,
  BuildingType,
  LandResponse, LandType, LegalPersonResponse,
  MovablePropertyResponse, MovablePropertyType, OrganizationType
} from "../../../web-api-client";
import {MAT_DIALOG_DATA, MatDialogRef} from "@angular/material/dialog";
import {DatePipe, NgIf, NgTemplateOutlet} from "@angular/common";
import {MatCell} from "@angular/material/table";
import {TranslatePipe} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {CoOwnerComponent} from "../../../lost-properties/co-owner/co-owner.component";
import {MatLabel} from "@angular/material/form-field";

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
    MatCell,
    TranslatePipe,
    MatIcon,
    CoOwnerComponent,
    NgIf,
    MatLabel,
    DatePipe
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

  ownerAsCoOwner: {
    id: string;
    fullName: string;
    socialCard: string;
    ownershipPercentage?: number;
  };

  constructor() {
    const propertyData = this.data.propertyData;

    this.ownerAsCoOwner = {
      id: 'owner',
      fullName: propertyData.ownerFullName,
      socialCard: propertyData.ownerSocialCard,
      ...(this.data.propertyType === PropertyType.legalEntities && {
        ownershipPercentage: (propertyData as LegalPersonResponse).ownershipPercentage
      })
    };
  }
}
