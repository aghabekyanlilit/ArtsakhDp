import { Component, DestroyRef, inject, OnInit, Input, signal } from '@angular/core';
import {MatButton, MatMiniFabButton} from "@angular/material/button";
import {MatTooltipModule} from "@angular/material/tooltip";
import {MatIcon} from "@angular/material/icon";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";import {BuildingType, LandResponse, LandType, VerificationStatus} from "../../web-api-client";
import {ActivatedRoute, Router} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import { delay, finalize, map, tap } from "rxjs";
import {EmptyViewComponent} from "../../shared/empty-view/empty-view.component";
import {LandCardComponent} from "../../shared/lost-property-cards/land-card/land-card.component";
import { LostPropertiesService } from "../lost-properties.service";
import { UserStateService } from '../../core/services/user-state.service';
import {BuildingCardComponent} from "../../shared/lost-property-cards/building-card/building-card.component";
import {PageLoaderComponent} from "../../shared/page-loader/page-loader.component";
import {NgTemplateOutlet} from "@angular/common";

@Component({
  selector: 'app-lands',
  standalone: true,
  imports: [
    MatButton,
    MatTooltipModule,
    MatIcon,
    TranslatePipe,
    EmptyViewComponent,
    LandCardComponent,
    BuildingCardComponent,
    PageLoaderComponent,
    NgTemplateOutlet
  ],
  templateUrl: './lands.component.html',
  styleUrl: './lands.component.css'
})
export class LandsComponent implements OnInit{
  private destroyRef = inject(DestroyRef);
  private router = inject(Router);
  private activatedRoute = inject(ActivatedRoute);
  private lostPropertiesService = inject(LostPropertiesService);
  private translate = inject(TranslateService);
  protected readonly BuildingType = BuildingType;
  protected readonly LandType = LandType;
  landPlots = signal<LandResponse[]>([]);
  coOwnedLandPlots = signal<LandResponse[]>([]);
  user = inject(UserStateService).user;
  protected loading = signal(false);

  @Input() legalPersonId?: string;
  @Input() ownerPersonId?: string;

  ngOnInit() {
    this.loadLands();

    this.translate.onLangChange.pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(() => this.loadLands())
    ).subscribe()
  }

  get isApprovedCustomer() {
    return this.user()?.roles.includes('Customer') && this.user()?.verificationStatus == VerificationStatus.Approved;
  }

  get isCustomer() {
    return this.user()?.roles.includes('Customer');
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

  loadLands(){
    this.loading.set(true);
    this.lostPropertiesService.getUserLands(null, this.legalPersonId).pipe(
      tap(res => {
        this.landPlots.set(res.filter(x => !x.isAttached));
        this.coOwnedLandPlots.set(res.filter(x => x.isAttached));
      }),
      delay(1000),
      finalize(() => this.loading.set(false))
    ).subscribe();
  }

    protected readonly VerificationStatus = VerificationStatus;
}
