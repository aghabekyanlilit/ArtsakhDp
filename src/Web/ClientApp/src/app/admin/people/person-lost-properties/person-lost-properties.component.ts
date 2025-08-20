import {Component, computed, DestroyRef, inject, Inject, OnInit, signal} from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {TranslateModule} from "@ngx-translate/core";
import {MatTab, MatTabChangeEvent, MatTabGroup, MatTabLabel} from "@angular/material/tabs";
import {
  BuildingResponse,
  BuildingType,
  LandResponse,
  LegalPersonResponse,
  MovablePropertyResponse
} from "../../../web-api-client";
import {BuildingCardComponent} from "../../../shared/lost-property-cards/building-card/building-card.component";
import {takeUntilDestroyed, toSignal} from "@angular/core/rxjs-interop";
import {catchError, map, switchMap, tap} from "rxjs/operators";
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
import {finalize, throwError} from "rxjs";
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
    LegalEntityCardComponent,
    LoaderComponent,
  ],
  templateUrl: './person-lost-properties.component.html',
  styleUrl: './person-lost-properties.component.css'
})
export class PersonLostPropertiesComponent implements OnInit {
  readonly destroyRef = inject(DestroyRef);

  #lp = inject(LostPropertiesService);
  #route = inject(ActivatedRoute);

  selectedIndex = 0; // start on first tab
  personId = signal(this.#route.snapshot.params['personId']); // You could change this based on routing or UI interaction
  isLoading = signal(true);

  ngOnInit() {
    this.loadBuildings();
  }


  onTabChange(event: MatTabChangeEvent) {
    this.selectedIndex = event.index;
    switch (event.index) {
      case 0:
        this.loadBuildings();
        break;
      case 1:
        this.loadLands();
        break;
      case 2:
        this.loadMovableProperties();
        break;
      case 3:
        this.loadLegalEntities();
        break;
      default:
        this.loadBuildings();
    }
  }

  buildings: BuildingResponse[] = [];
  lands: LandResponse[] = [];
  movableProperties: MovablePropertyResponse[] = [];
  legalEntities: LegalPersonResponse[] = [];

  loadBuildings() {
    this.isLoading.set(true);
    this.#lp.getCoOwnedBuildings(this.personId()).pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(buildings => {
        this.buildings = buildings;
        this.isLoading.set(false);
      }),
      catchError(res => {
        this.isLoading.set(false)
        return throwError(() => res.errors)
      })
    ).subscribe();
  }

  loadLands() {
    this.isLoading.set(true);
    this.#lp.getCoOwnedLands(this.personId()).pipe(
      tap(lands => {
        this.lands = lands;
        this.isLoading.set(false);
      })
    ).subscribe();
  }

  loadMovableProperties() {
    this.isLoading.set(true);
    this.#lp.getCoOwnedMovableProperties(this.personId()).pipe(
      tap(movableProperties => {
        this.movableProperties = movableProperties;
        this.isLoading.set(false);
      })
    ).subscribe();
  }

  loadLegalEntities() {
    this.isLoading.set(true);
    this.#lp.getCoOwnedLegalPeople(this.personId()).pipe(
      tap(legalEntities => {
        this.legalEntities = legalEntities;
        this.isLoading.set(false);
      })
    ).subscribe();
  }

  protected readonly BuildingType = BuildingType;

}
