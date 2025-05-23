import {Component, inject} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatButton, MatMiniFabButton} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {MatCardModule} from "@angular/material/card";
import {BuildingType} from "../../web-api-client";
import {FileViewComponent} from "../../shared/file-view/file-view.component";
import {CoOwnerComponent} from "../../shared/co-owner/co-owner.component";
import {ActivatedRoute, Router} from "@angular/router";

@Component({
  selector: 'app-buildings',
  standalone: true,
  imports: [
    TranslatePipe,
    MatButton,
    MatIcon,
    MatCardModule,
    MatMiniFabButton,
    FileViewComponent,
    CoOwnerComponent
  ],
  templateUrl: './buildings.component.html',
  styleUrl: './buildings.component.css'
})
export class BuildingsComponent {

  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  protected readonly BuildingType = BuildingType;

  buildings: any[] = [
    {
      id: '1',
      buildingType: BuildingType.Apartment,
      area: 120.5,
      address: {
        republicName: 'Армения',
        provinceName: 'Ереван',
        communityName: 'Шенгавит',
        streetAndNumber: 'Нжде 4',
        id: ''
      },
      certificateNumber: 'CERT123',
      certificateDetails: 'Energy efficiency certificate',
      files: [
        {
          id: '',
          path: '',
          copyPath: '',
          fileSize: 1024,
          extenstion: '',
          filename: 'testname.pdf'
        }
      ],
      coOwners: [
        {
          id: '',
          fullname: 'Арсен К.',
          socialCard: '1020304050'
        }
      ]
    }
  ]

  addBuilding() {
    this.router.navigate(['create'], { relativeTo: this.activatedRoute });
  }

}
