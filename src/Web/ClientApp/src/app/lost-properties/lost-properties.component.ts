import {Component, inject} from '@angular/core';
import {MatCardModule} from "@angular/material/card";
import {TranslatePipe} from "@ngx-translate/core";
import {AssetType} from "../core/enums/asset-type.enum";
import {ActivatedRoute, Router} from "@angular/router";

@Component({
  selector: 'app-lost-properties',
  standalone: true,
  imports: [MatCardModule, TranslatePipe],
  templateUrl: './lost-properties.component.html',
  styleUrl: './lost-properties.component.css'
})
export class LostPropertiesComponent {
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  navigate(category: AssetType) {
    switch (category) {
      case AssetType.Building:
        this.router.navigate(['buildings'], {relativeTo: this.activatedRoute});
        break;
      case AssetType.Land:
        this.router.navigate(['lands'], {relativeTo: this.activatedRoute});
        break;
      case AssetType.MovableProperty:
        this.router.navigate(['movable-properties'], {relativeTo: this.activatedRoute});
        break;
      case AssetType.LegalPerson:
        this.router.navigate(['legal-entities'], {relativeTo: this.activatedRoute});
        break;
      default:

    }
  }

  protected readonly AssetType = AssetType;
}
