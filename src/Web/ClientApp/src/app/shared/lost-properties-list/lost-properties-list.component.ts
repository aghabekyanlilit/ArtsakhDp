import { Component, DestroyRef, inject, Input, input, OnInit, signal } from '@angular/core';
import { BuildingCardComponent } from '../lost-property-cards/building-card/building-card.component';
import { EmptyViewComponent } from '../empty-view/empty-view.component';
import { LandCardComponent } from '../lost-property-cards/land-card/land-card.component';
import { LegalEntityCardComponent } from '../lost-property-cards/legal-entity-card/legal-entity-card.component';
import { LoaderComponent } from '../loader/loader.component';
import { MatIcon } from '@angular/material/icon';
import { MatTab, MatTabChangeEvent, MatTabGroup, MatTabLabel } from '@angular/material/tabs';
import { MovablePropertyCardComponent } from '../lost-property-cards/movable-property-card/movable-property-card.component';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ActionType, InformationType } from '../../auth-api-client';
import { LostPropertiesService } from '../../admin/lost-properties/lost-properties.service';
import { LostPropertiesService as UserLPService } from '../../lost-properties/lost-properties.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  BuildingResponse,
  LandResponse,
  LegalPersonResponse,
  MovablePropertyResponse,
  BuildingType,
} from '../../web-api-client';
import { catchError, tap } from 'rxjs/operators';
import { Observable, throwError } from 'rxjs';
import { UserStateService } from '../../core/services/user-state.service';
import { Router } from '@angular/router';
import { MatButton } from '@angular/material/button';

@Component({
  selector: 'app-lost-properties-list',
  standalone: true,
  imports: [
    BuildingCardComponent,
    EmptyViewComponent,
    LandCardComponent,
    LegalEntityCardComponent,
    LoaderComponent,
    MatIcon,
    MatTab,
    MatTabGroup,
    MatTabLabel,
    MovablePropertyCardComponent,
    TranslatePipe,
    MatButton,
  ],
  templateUrl: './lost-properties-list.component.html',
  styleUrl: './lost-properties-list.component.css',
})
export class LostPropertiesListComponent implements OnInit {
  readonly destroyRef = inject(DestroyRef);
  #lp = inject(LostPropertiesService);
  #userLP = inject(UserLPService);
  #router = inject(Router);
  #userService = inject(UserStateService);
  #translate = inject(TranslateService);
  selectedIndex = 0; // start on first tab
  isLoading = signal(true);
  informationType = InformationType;
  protected readonly BuildingType = BuildingType;
  personId = input<string>();
  owningType = input<'Person' | 'Family' | 'CoOwner'>();

  buildings: BuildingResponse[] = [];
  coOwnedBuildings: BuildingResponse[] = [];
  lands: LandResponse[] = [];
  coOwnedLands: LandResponse[] = [];
  movableProperties: MovablePropertyResponse[] = [];
  coOwnedMovableProperties: MovablePropertyResponse[] = [];
  legalEntities: LegalPersonResponse[] = [];
  coOwnedLegalEntities: LegalPersonResponse[] = [];

  @Input() hideAddButton: boolean = false;
  ngOnInit() {
    this.loadBuildings();

    this.#translate.onLangChange
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => {
          switch (this.selectedIndex) {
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
        }),
      )
      .subscribe();
  }

  get hasAddPermission() {
    const user = this.#userService.user;
    return (
      user()?.roles.includes('SuperAdmin') ||
      user()?.roles.includes('Admin') ||
      user()?.roles.includes('Coordinator')
    );
  }

  hasEditPermission(type: InformationType): boolean {
    const user = this.#userService.user;

    return (
      user()?.permissions.some(
        (p) => p.actionTypes.includes(ActionType.Edit) && p.informationType === type,
      ) || user().roles.includes('SuperAdmin')
    );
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

  loadBuildings() {
    this.isLoading.set(true);
    let request: Observable<any>;

    if (this.owningType() == 'Person') {
      request = this.#userLP.getUserBuildings(this.personId());
    } else if (this.owningType() == 'Family') {
      request = this.#lp.getFamilyBuildings(this.personId());
    } else {
      request = this.#lp.getCoOwnedBuildings(this.personId());
    }

    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((buildings) => {
          this.buildings = buildings.filter((x) => !x.isAttached);
          this.coOwnedBuildings = buildings.filter((x) => x.isAttached);
          this.isLoading.set(false);
        }),
        catchError((res) => {
          this.isLoading.set(false);
          return throwError(() => res.errors);
        }),
      )
      .subscribe();
  }

  loadLands() {
    this.isLoading.set(true);
    let request: Observable<any>;

    if (this.owningType() == 'Person') {
      request = this.#userLP.getUserLands(this.personId());
    } else if (this.owningType() == 'Family') {
      request = this.#lp.getFamilyLands(this.personId());
    } else {
      request = this.#lp.getCoOwnedLands(this.personId());
    }

    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((lands) => {
          this.lands = lands.filter((x) => !x.isAttached);
          this.coOwnedLands = lands.filter((x) => x.isAttached);
          this.isLoading.set(false);
        }),
        catchError((res) => {
          this.isLoading.set(false);
          return throwError(() => res.errors);
        }),
      )
      .subscribe();
  }

  loadMovableProperties() {
    this.isLoading.set(true);
    let request: Observable<any>;

    if (this.owningType() == 'Person') {
      request = this.#userLP.getUserMovableProperties(this.personId());
    } else if (this.owningType() == 'Family') {
      request = this.#lp.getFamilyMovableProperties(this.personId());
    } else {
      request = this.#lp.getCoOwnedMovableProperties(this.personId());
    }

    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((movableProperties) => {
          this.movableProperties = movableProperties.filter((x) => !x.isAttached);
          this.coOwnedMovableProperties = movableProperties.filter((x) => x.isAttached);
          this.isLoading.set(false);
        }),
        catchError((res) => {
          this.isLoading.set(false);
          return throwError(() => res.errors);
        }),
      )
      .subscribe();
  }

  loadLegalEntities() {
    this.isLoading.set(true);
    let request: Observable<any>;

    if (this.owningType() == 'Person') {
      request = this.#userLP.getUserLegalEntities(this.personId());
    } else if (this.owningType() == 'Family') {
      request = this.#lp.getFamilyLegalPeople(this.personId());
    } else {
      request = this.#lp.getCoOwnedLegalPeople(this.personId());
    }

    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((legalEntities) => {
          this.legalEntities = legalEntities.filter((x) => !x.isAttached);
          this.coOwnedLegalEntities = legalEntities.filter((x) => x.isAttached);
          this.isLoading.set(false);
        }),
        catchError((res) => {
          this.isLoading.set(false);
          return throwError(() => res.errors);
        }),
      )
      .subscribe();
  }

  addProperty(type: string) {
    this.#router.navigate(['/lost-properties/' + type + '/new'], {
      queryParams: { ownerPersonId: this.personId() },
    });
  }
}
