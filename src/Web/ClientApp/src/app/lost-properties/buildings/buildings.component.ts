import { Component, DestroyRef, inject, OnInit, signal, Input } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { MatButton } from '@angular/material/button';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatIcon } from '@angular/material/icon';
import { MatCardModule } from '@angular/material/card';
import { BuildingResponse, BuildingType, VerificationStatus } from '../../web-api-client';
import { ActivatedRoute, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { tap } from 'rxjs/operators';
import { EmptyViewComponent } from '../../shared/empty-view/empty-view.component';
import { BuildingCardComponent } from '../../shared/lost-property-cards/building-card/building-card.component';
import { LostPropertiesService } from '../lost-properties.service';
import { UserStateService } from '../../core/services/user-state.service';
import { delay, finalize } from 'rxjs';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';
import { NgTemplateOutlet } from '@angular/common';

@Component({
  selector: 'app-buildings',
  standalone: true,
  imports: [
    TranslatePipe,
    MatButton,
    MatTooltipModule,
    MatIcon,
    MatCardModule,
    EmptyViewComponent,
    BuildingCardComponent,
    PageLoaderComponent,
    NgTemplateOutlet,
  ],
  templateUrl: './buildings.component.html',
  styleUrl: './buildings.component.css',
})
export class BuildingsComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private router = inject(Router);
  private activatedRoute = inject(ActivatedRoute);
  private lostPropertiesService = inject(LostPropertiesService);
  private translate = inject(TranslateService);
  protected readonly BuildingType = BuildingType;
  @Input() legalPersonId?: string;
  @Input() ownerPersonId?: string;
  @Input() hideAddButton: boolean = false;

  buildings = signal<BuildingResponse[]>([]);
  coOwnedBuildings = signal<BuildingResponse[]>([]);
  user = inject(UserStateService).user;
  protected loading = signal(false);

  ngOnInit() {
    this.loadBuildings();

    this.translate.onLangChange
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.loadBuildings()),
      )
      .subscribe();
  }

  get isApprovedCustomer() {
    return (
      this.user()?.roles.includes('Customer') &&
      this.user()?.verificationStatus == VerificationStatus.Approved
    );
  }

  get isCustomer() {
    return this.user()?.roles.includes('Customer');
  }

  get isAdmin() {
    return (
      this.user()?.roles.includes('SuperAdmin') ||
      this.user()?.roles.includes('Admin') ||
      this.user()?.roles.includes('Coordinator')
    );
  }

  addBuilding() {
    if (this.legalPersonId) {
      this.router.navigate(['/lost-properties/buildings/new'], {
        queryParams: { legalPersonId: this.legalPersonId, ownerPersonId: this.ownerPersonId },
      });
    } else {
      this.router.navigate(['new'], { relativeTo: this.activatedRoute });
    }
  }

  loadBuildings() {
    this.loading.set(true);
    this.lostPropertiesService
      .getUserBuildings(null, this.legalPersonId)
      .pipe(
        tap((res) => {
          this.buildings.set(res.filter((x) => !x.isAttached));
          this.coOwnedBuildings.set(res.filter((x) => x.isAttached));
        }),
        delay(1000),
        finalize(() => {
          this.loading.set(false);
        }),
      )
      .subscribe();
  }

  protected readonly VerificationStatus = VerificationStatus;
}
