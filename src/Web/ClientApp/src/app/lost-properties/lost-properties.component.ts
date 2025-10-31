import {Component, inject, signal} from '@angular/core';
import {MatCardModule} from "@angular/material/card";
import {TranslatePipe} from "@ngx-translate/core";
import {AssetType} from "../core/enums/asset-type.enum";
import {ActivatedRoute, Router} from "@angular/router";
import {NgForOf, NgIf} from "@angular/common";
import {LoaderComponent} from "../shared/loader/loader.component";

@Component({
  selector: 'app-lost-properties',
  standalone: true,
  imports: [MatCardModule, TranslatePipe, NgForOf, LoaderComponent, NgIf],
  templateUrl: './lost-properties.component.html',
  styleUrl: './lost-properties.component.css'
})
export class LostPropertiesComponent {
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  protected readonly AssetType = AssetType;

  cards = [
    { imgSrc: "assets/images/buildings.svg", name: "lostProperties.buildings", type: AssetType.Building},
    { imgSrc: "assets/images/lands.svg", name: "lostProperties.landPlots", type: AssetType.Land},
    { imgSrc: "assets/images/movable-property.svg", name: "lostProperties.movableProperty", type: AssetType.MovableProperty},
    { imgSrc: "assets/images/legal-entities.svg", name: "lostProperties.legalEntities", type: AssetType.LegalPerson},
  ]

  isLoading = signal<boolean>(true);
  loadedCount = 0;

  onLoad() {
    console.log('aaaaaaaaaaaaaaa')
    this.loadedCount++;
    if (this.loadedCount === this.cards.length) {
      this.isLoading.set(false);
    }
  }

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
}
