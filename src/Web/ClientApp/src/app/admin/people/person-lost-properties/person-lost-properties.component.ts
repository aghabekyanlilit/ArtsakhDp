import {Component, computed, DestroyRef, inject, Inject, OnInit, signal} from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {TranslateModule} from "@ngx-translate/core";
import {MatTab, MatTabGroup, MatTabLabel} from "@angular/material/tabs";
import {
  BuildingResponse,
  BuildingType,
  LandResponse,
  LegalPersonResponse,
  MovablePropertyResponse
} from "../../../web-api-client";
import {BuildingCardComponent} from "../../../shared/lost-property-cards/building-card/building-card.component";
import {takeUntilDestroyed, toSignal} from "@angular/core/rxjs-interop";
import {map, switchMap, tap} from "rxjs/operators";
import {ActivatedRoute} from "@angular/router";
import {
  MovablePropertyCardComponent
} from "../../../shared/lost-property-cards/movable-property-card/movable-property-card.component";
import {LandCardComponent} from "../../../shared/lost-property-cards/land-card/land-card.component";
import {EmptyViewComponent} from "../../../shared/empty-view/empty-view.component";
import {PeopleService} from "../people.service";
import {HttpClient} from "@angular/common/http";
import {DomSanitizer} from "@angular/platform-browser";
import {LostPropertiesService} from "../../lost-properties/lost-properties.service";
import {LoaderComponent} from "../../../shared/loader/loader.component";
import {finalize} from "rxjs";
import {NgForOf, NgIf} from "@angular/common";
import {
  LegalEntityCardComponent
} from "../../../shared/lost-property-cards/legal-entity-card/legal-entity-card.component";

@Component({
  selector: 'app-person-lost-properties',
  standalone: true,
  imports: [
    MatIcon,
    TranslateModule,
    MatTabGroup,
    MatTab,
    MatTabLabel,
    BuildingCardComponent,
    MovablePropertyCardComponent,
    LandCardComponent,
    EmptyViewComponent,
    LoaderComponent,
    NgIf,
    NgForOf,
    LegalEntityCardComponent,
  ],
  templateUrl: './person-lost-properties.component.html',
  styleUrl: './person-lost-properties.component.css'
})
export class PersonLostPropertiesComponent {
  readonly destroyRef = inject(DestroyRef);


  #lp = inject(LostPropertiesService);
  #route = inject(ActivatedRoute);

  personId = signal(this.#route.snapshot.params['personId']); // You could change this based on routing or UI interaction
  isLoading = signal(false);

    ngOnInit() {
      this.loadBuildings();
      this.loadLands();
      this.loadMovableProperties();
      this.loadLegalEntities();
/*      this.activatedRoute.data.pipe(
        takeUntilDestroyed(this.destroyRef),
        map((res: any) => res.data as BuildingResponse[]),
        tap((res: any) =>{
          this.buildings.set(res);
        }),
      ).subscribe();*/

    }
  buildings: BuildingResponse[] = [];
  lands: LandResponse[] = [];
  movableProperties: MovablePropertyResponse[] = [];
  legalEntities: LegalPersonResponse[] = [];

  loadBuildings() {
    this.#lp.getCoOwnedBuildings(this.personId()).pipe(
      tap(buildings => {
        this.buildings = buildings;
      })
    ).subscribe();
  }
  loadLands() {
    this.#lp.getCoOwnedLands(this.personId()).pipe(
      tap(lands => {
        this.lands = lands;
      })
    ).subscribe();
  }
  loadMovableProperties() {
    this.#lp.getCoOwnedMovableProperties(this.personId()).pipe(
      tap(movableProperties => {
        this.movableProperties = movableProperties;
      })
    ).subscribe();
  }
  loadLegalEntities() {
    this.#lp.getCoOwnedLegalPeople(this.personId()).pipe(
      tap(legalEntities => {
        this.legalEntities = legalEntities;
      })
    ).subscribe();
  }

  protected readonly BuildingType = BuildingType;

}
