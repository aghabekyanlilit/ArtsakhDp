import { Component, DestroyRef, inject, OnInit, Input, signal } from '@angular/core';
import {MatButton, MatMiniFabButton} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {TranslatePipe} from "@ngx-translate/core";import {BuildingType, LandResponse, LandType, VerificationStatus} from "../../web-api-client";
import {ActivatedRoute, Router} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {EmptyViewComponent} from "../../shared/empty-view/empty-view.component";
import {LandCardComponent} from "../../shared/lost-property-cards/land-card/land-card.component";
import { LostPropertiesService } from "../lost-properties.service";
import { UserStateService } from '../../core/services/user-state.service';
import {BuildingCardComponent} from "../../shared/lost-property-cards/building-card/building-card.component";

@Component({
  selector: 'app-lands',
  standalone: true,
  imports: [
    MatButton,
    MatIcon,
    TranslatePipe,
    EmptyViewComponent,
    LandCardComponent,
    BuildingCardComponent
  ],
  templateUrl: './lands.component.html',
  styleUrl: './lands.component.css'
})
export class LandsComponent implements OnInit{
  readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly lostPropertiesService = inject(LostPropertiesService);
  protected readonly BuildingType = BuildingType;
  protected readonly LandType = LandType;
  landPlots = signal<LandResponse[]>([]);
  coOwnedLandPlots = signal<LandResponse[]>([]);
  user = inject(UserStateService).user;

  @Input() legalPersonId?: string;
  @Input() ownerPersonId?: string;

  ngOnInit() {
    if (this.legalPersonId) {
      this.lostPropertiesService.getUserLands(null, this.legalPersonId).pipe(
        tap(res => {
          this.landPlots.set(res.filter(x => !x.isAttached));
          this.coOwnedLandPlots.set(res.filter(x => x.isAttached));
        })
      ).subscribe();
    }
    else {
      this.activatedRoute.data.pipe(
        takeUntilDestroyed(this.destroyRef),
        map((res: any) => res.data as LandResponse[]),
        tap(res => {
          this.landPlots.set(res.filter(x => !x.isAttached));
          this.coOwnedLandPlots.set(res.filter(x => x.isAttached));
        }),
      ).subscribe();
    }
  }

  get isApprovedCustomer() {
    return this.user()?.roles.includes('Customer') && this.user()?.verificationStatus == VerificationStatus.Approved;
  }

  get isAdmin(){
    return this.user()?.roles.includes('SuperAdmin') || this.user()?.roles.includes('Admin')
      || this.user()?.roles.includes('Coordinator');
  }

  addLandPlot() {
    if (this.legalPersonId) {
      this.router.navigate(
        ['/lost-properties/lands/new'],
        { queryParams: { legalPersonId: this.legalPersonId, ownerPersonId: this.ownerPersonId } }
      );
    } else {
      this.router.navigate(['new'], { relativeTo: this.activatedRoute });
    }
  }

    protected readonly VerificationStatus = VerificationStatus;
}
