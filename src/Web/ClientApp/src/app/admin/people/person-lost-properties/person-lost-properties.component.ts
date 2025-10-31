import {Component, computed, DestroyRef, inject, input, OnInit, signal} from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {TranslateModule} from "@ngx-translate/core";
import {MatTab, MatTabChangeEvent, MatTabGroup, MatTabLabel} from "@angular/material/tabs";
import {
  BuildingResponse,
  BuildingType, CoOwnedBuildingResponse, CoOwnedLegalPersonResponse, CoOwnedMovablePropertyResponse,
  LandResponse,
  LegalPersonResponse,
  MovablePropertyResponse
} from "../../../web-api-client";
import {BuildingCardComponent} from "../../../shared/lost-property-cards/building-card/building-card.component";
import {takeUntilDestroyed, toSignal} from "@angular/core/rxjs-interop";
import {catchError, concatMap, tap} from "rxjs/operators";
import {ActivatedRoute} from "@angular/router";
import {
  MovablePropertyCardComponent
} from "../../../shared/lost-property-cards/movable-property-card/movable-property-card.component";
import {LandCardComponent} from "../../../shared/lost-property-cards/land-card/land-card.component";
import {EmptyViewComponent} from "../../../shared/empty-view/empty-view.component";
import {LostPropertiesService} from "../../lost-properties/lost-properties.service";
import {LostPropertiesService as UserLPService} from "../../../lost-properties/lost-properties.service";
import {LoaderComponent} from "../../../shared/loader/loader.component";
import {filter, throwError} from "rxjs";
import {
  LegalEntityCardComponent
} from "../../../shared/lost-property-cards/legal-entity-card/legal-entity-card.component";
import {ActionType, InformationType, UsersClient} from "../../../auth-api-client";
import {LanguageSupportService} from "../../../core/services/language-support.service";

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
  #users = inject(UsersClient);
  #lp = inject(LostPropertiesService);
  #userLP = inject(UserLPService);
  #route = inject(ActivatedRoute);
  #languageService = inject(LanguageSupportService);
  selectedIndex = 0; // start on first tab
  personId = signal(this.#route.snapshot.params['personId']); // You could change this based on routing or UI interaction
  isLoading = signal(true);
  personIdFromAdmin = input<string>();
  private user$ = computed(() =>
    this.#users.users_GetUserInfo(this.#languageService.currentLanguageEnum)
  );
  user = toSignal(this.user$(), {initialValue: null});
  informationType = InformationType;

  ngOnInit() {
    this.loadBuildings();
  }

  hasEditPermission(type: InformationType): boolean {
    const user = this.user();
    if (!user) return false;
    return user.permissions.some(
      p => p.actionTypes.includes(ActionType.Edit) && p.informationType === type
    ) || user.roles.includes('SuperAdmin');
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
  coOwnedBuildings: BuildingResponse[] = [];
  lands: LandResponse[] = [];
  coOwnedLands: LandResponse[] = [];
  movableProperties: MovablePropertyResponse[] = [];
  coOwnedMovableProperties: MovablePropertyResponse[] = [];
  legalEntities: LegalPersonResponse[] = [];
  coOwnedLegalEntities: LegalPersonResponse[] = [];

  loadBuildings() {
    console.log("aaaaaaaaaaaaaa");
    this.isLoading.set(true);

    const request = this.personIdFromAdmin()
      ? this.#lp.getFamilyBuildings(this.personIdFromAdmin()) : this.#userLP.getUserBuildings(this.personId());

    request.pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(buildings => {
        this.buildings = buildings.filter(x => !x.isAttached);
        this.coOwnedBuildings = buildings.filter(x => x.isAttached);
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

    const request = this.personIdFromAdmin()
      ? this.#lp.getFamilyLands(this.personIdFromAdmin()) : this.#userLP.getUserLands(this.personId());

    request.pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(lands => {
        this.lands = lands.filter(x => !x.isAttached);
        this.coOwnedLands = lands.filter(x => x.isAttached);
        this.isLoading.set(false);
      }),
      catchError(res => {
        this.isLoading.set(false)
        return throwError(() => res.errors)
      })
    ).subscribe();
  }

  loadMovableProperties() {
    this.isLoading.set(true);

    const request = this.personIdFromAdmin()
      ? this.#lp.getFamilyMovableProperties(this.personIdFromAdmin())
      : this.#userLP.getUserMovableProperties(this.personId());

    request.pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(movableProperties => {
        this.movableProperties = movableProperties.filter(x => !x.isAttached);
        this.coOwnedMovableProperties = movableProperties.filter(x => x.isAttached);
        this.isLoading.set(false);
      }),
      catchError(res => {
        this.isLoading.set(false)
        return throwError(() => res.errors)
      })
    ).subscribe();
  }

  loadLegalEntities() {
    this.isLoading.set(true);

    const request = this.personIdFromAdmin()
      ? this.#lp.getFamilyLegalPeople(this.personIdFromAdmin()) : this.#userLP.getUserLegalEntities(this.personId());

    request.pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(legalEntities => {
        this.legalEntities = legalEntities.filter(x => !x.isAttached);
        this.coOwnedLegalEntities = legalEntities.filter(x => x.isAttached);
        this.isLoading.set(false);
      }),
      catchError(res => {
        this.isLoading.set(false)
        return throwError(() => res.errors)
      })
    ).subscribe();
  }

  protected readonly BuildingType = BuildingType;

}
