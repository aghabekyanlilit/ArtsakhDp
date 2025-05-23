import {Component, inject} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {MatButtonModule} from "@angular/material/button";
import {CoOwnerComponent} from "../../shared/co-owner/co-owner.component";
import {FileViewComponent} from "../../shared/file-view/file-view.component";
import {MatCard, MatCardContent, MatCardTitle} from "@angular/material/card";
import {MovablePropertyType} from "../../web-api-client";
import {FileSizePipe} from "../../shared/file-view/file-size.pipe";
import {ActivatedRoute, Router} from "@angular/router";

@Component({
  selector: 'app-movable-properties',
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
    FileSizePipe
  ],
  templateUrl: './movable-properties.component.html',
  styleUrl: './movable-properties.component.css'
})
export class MovablePropertiesComponent {


  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);

  movableProperties: any[] = [
    {
      id: '1',
      type: MovablePropertyType.AgriculturalEquipment,
      brand: 'Toyota',
      bodyType: 'Пикап',
      releaseDate: new Date(),
      vinCode: 'JTFST22P700123456',
      registrationNumber: 'О32 РТ 96',
      technicalPassportFiles: [
        {
          id: '',
          path: '',
          copyPath: '',
          fileSize: 1024,
          extenstion: '',
          filename: 'testname.pdf'
        }
      ],
      ownershipDocumentFiles: [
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
  addMovableProperty(){
    this.router.navigate(['create'], { relativeTo: this.activatedRoute });
  }

  protected readonly MovablePropertyType = MovablePropertyType;
}
