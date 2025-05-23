import {Component, inject} from '@angular/core';
import {MatButton, MatMiniFabButton} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {TranslatePipe} from "@ngx-translate/core";
import {CoOwnerComponent} from "../../shared/co-owner/co-owner.component";
import {FileViewComponent} from "../../shared/file-view/file-view.component";
import {MatCard, MatCardContent, MatCardTitle} from "@angular/material/card";
import {BuildingType, LandType} from "../../web-api-client";
import {ActivatedRoute, Router} from "@angular/router";

@Component({
  selector: 'app-lands',
  standalone: true,
  imports: [
    MatButton,
    MatIcon,
    TranslatePipe,
    CoOwnerComponent,
    FileViewComponent,
    MatCard,
    MatCardContent,
    MatCardTitle,
    MatMiniFabButton
  ],
  templateUrl: './lands.component.html',
  styleUrl: './lands.component.css'
})
export class LandsComponent {


  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);

  landPlots: any[] = [
    {
      id: '1',
      landType: LandType.Industrial,
      area: 3000,
      certificateNumber: '1254541685132',
      address: {
        republicName: 'Армения',
        provinceName: 'Ереван',
        communityName: 'Шенгавит',
        streetAndNumber: 'Нжде 4',
        id: ''
      },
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
  addLandPlot(){
    this.router.navigate(['create'], { relativeTo: this.activatedRoute });
  }

  protected readonly BuildingType = BuildingType;
  protected readonly LandType = LandType;
}
