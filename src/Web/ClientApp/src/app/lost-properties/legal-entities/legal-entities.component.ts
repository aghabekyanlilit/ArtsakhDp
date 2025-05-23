import {Component, inject} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {MatButtonModule} from "@angular/material/button";
import {CoOwnerComponent} from "../../shared/co-owner/co-owner.component";
import {FileViewComponent} from "../../shared/file-view/file-view.component";
import {MatCard, MatCardContent, MatCardTitle} from "@angular/material/card";
import {MovablePropertyType} from "../../web-api-client";
import {OrganizationType} from "../../core/enums/OrganizationType";
import {MatTabsModule} from '@angular/material/tabs';
import {EmptyViewComponent} from "../../shared/empty-view/empty-view.component";
import {ActivatedRoute, Router} from "@angular/router";
@Component({
  selector: 'app-legal-entities',
  standalone: true,
  imports: [
    TranslatePipe,
    MatIcon,
    MatButtonModule,
    CoOwnerComponent,
    FileViewComponent,
    MatCard,
    MatCardContent,
    MatCardTitle,
    MatTabsModule,
    EmptyViewComponent
  ],
  templateUrl: './legal-entities.component.html',
  styleUrl: './legal-entities.component.css'
})
export class LegalEntitiesComponent {


  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);

  legalEntities: any[] = [
    {
      name: 'ИМЯ',
      taxNumber: '01020306',
      organizationType: OrganizationType.LLC,
      registrationNumber: '102030405060',
      registrationDate: new Date(),
      address: {
        republicName: 'Армения',
        provinceName: 'Ереван',
        communityName: 'Шенгавит',
        streetAndNumber: 'Нжде 4',
        id: ''
      },
      ownershipPercentage: 10,
      lastYearTurnover: 10000,
      assetsValue: 1000,
      businessEstimatedValue: 2500000,
      person: {

      },
      legalPersonFiles: [],
      coOwners: [
        {
          id: '',
          fullname: 'Арсен К.',
          socialCard: '1020304050',
          sharePercentage: 25
        }
      ]
    }
  ]
  addLegalEntity(){
    this.router.navigate(['create'], { relativeTo: this.activatedRoute });
  }
  addBuilding() {}
  addLandPlot() {}
  addMovableProperty() {}

  protected readonly MovablePropertyType = MovablePropertyType;
  protected readonly OrganizationType = OrganizationType;
}
