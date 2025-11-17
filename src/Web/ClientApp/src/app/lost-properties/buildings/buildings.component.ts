import { Component, DestroyRef, inject, OnInit, signal, Input } from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatButton} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {MatCardModule} from "@angular/material/card";
import {
  BuildingResponse,
  BuildingType, VerificationStatus
} from "../../web-api-client";
import {ActivatedRoute, Router} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {EmptyViewComponent} from "../../shared/empty-view/empty-view.component";
import { BuildingCardComponent } from "../../shared/lost-property-cards/building-card/building-card.component";
import { LostPropertiesService } from "../lost-properties.service";
import { UserStateService } from '../../core/services/user-state.service';
import {ActionType, InformationType} from "../../auth-api-client";

@Component({
  selector: 'app-buildings',
  standalone: true,
  imports: [
    TranslatePipe,
    MatButton,
    MatIcon,
    MatCardModule,
    EmptyViewComponent,
    BuildingCardComponent
  ],
  templateUrl: './buildings.component.html',
  styleUrl: './buildings.component.css'
})
export class BuildingsComponent implements OnInit{
  readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly lostPropertiesService = inject(LostPropertiesService);
  protected readonly BuildingType = BuildingType;
  @Input() legalPersonId?: string;
  @Input() ownerPersonId?: string;

  buildings = signal<BuildingResponse[]>([]);
  coOwnedBuildings = signal<BuildingResponse[]>([]);
  user = inject(UserStateService).user;

  ngOnInit() {
    if (this.legalPersonId) {
      this.lostPropertiesService.getUserBuildings(null, this.legalPersonId).pipe(
        tap(res => {
          this.buildings.set(res.filter(x => !x.isAttached));
          this.coOwnedBuildings.set(res.filter(x => x.isAttached));
        })
      ).subscribe();
    }
    else {
      const resolvedData = this.activatedRoute.snapshot.data['data'] as BuildingResponse[];

      if (resolvedData) {
        this.buildings.set(resolvedData.filter(x => !x.isAttached));
        this.coOwnedBuildings.set(resolvedData.filter(x => x.isAttached));
      }
    }
  }

  get isApprovedCustomer() {
    return this.user()?.roles.includes('Customer')
      && this.user()?.verificationStatus == VerificationStatus.Approved;
  }

  get isAdmin(){
    return this.user()?.roles.includes('SuperAdmin') || this.user()?.roles.includes('Admin')
      || this.user()?.roles.includes('Coordinator');
  }

  addBuilding() {
    if (this.legalPersonId) {
      this.router.navigate(
        ['/lost-properties/buildings/new'],
        { queryParams: { legalPersonId: this.legalPersonId, ownerPersonId: this.ownerPersonId } }
      );
    } else {
      this.router.navigate(['new'], { relativeTo: this.activatedRoute });
    }
  }


  protected readonly VerificationStatus = VerificationStatus;
}
