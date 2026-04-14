import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { MatIcon } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatTooltipModule } from '@angular/material/tooltip';
import { LegalPersonResponse, MovablePropertyType, VerificationStatus } from '../../web-api-client';
import { OrganizationType } from '../../core/enums/OrganizationType';
import { MatTabsModule } from '@angular/material/tabs';
import { EmptyViewComponent } from '../../shared/empty-view/empty-view.component';
import { ActivatedRoute, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { map, tap, delay, finalize } from 'rxjs/operators';
import { LegalEntityCardComponent } from '../../shared/lost-property-cards/legal-entity-card/legal-entity-card.component';
import { CommonModule } from '@angular/common';
import { MatExpansionModule } from '@angular/material/expansion';
import { UserStateService } from '../../core/services/user-state.service';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';
import { NgTemplateOutlet } from '@angular/common';

@Component({
  selector: 'app-legal-entities',
  standalone: true,
  imports: [
    TranslatePipe,
    MatIcon,
    MatButtonModule,
    MatTooltipModule,
    MatTabsModule,
    EmptyViewComponent,
    LegalEntityCardComponent,
    CommonModule,
    MatExpansionModule,
    PageLoaderComponent,
    NgTemplateOutlet,
  ],
  templateUrl: './legal-entities.component.html',
  styleUrl: './legal-entities.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LegalEntitiesComponent implements OnInit {
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  private destroyRef = inject(DestroyRef);
  private translate = inject(TranslateService);
  protected readonly MovablePropertyType = MovablePropertyType;
  protected readonly OrganizationType = OrganizationType;
  legalEntities = signal<LegalPersonResponse[]>([]);
  coOwnedLegalEntities = signal<LegalPersonResponse[]>([]);
  user = inject(UserStateService).user;
  protected loading = signal(false);

  constructor() {
    this.translate.onLangChange
      .pipe(takeUntilDestroyed())
      .pipe(
        tap((_) => {
          const url = this.router.url;

          this.router.navigateByUrl('/', { skipLocationChange: true }).then(() => {
            this.router.navigateByUrl(url);
          });
        }),
      )
      .subscribe();
  }

  ngOnInit() {
    this.loading.set(true);
    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((res: any) => res.data as LegalPersonResponse[]),
        tap((res) => {
          this.legalEntities.set(res.filter((x) => !x.isAttached));
          this.coOwnedLegalEntities.set(res.filter((x) => x.isAttached));
        }),
        delay(1000),
        tap(() => this.loading.set(false)),
      )
      .subscribe({
        error: () => this.loading.set(false),
      });
  }

  addLegalEntity() {
    this.router.navigate(['new'], { relativeTo: this.activatedRoute });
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

  protected readonly VerificationStatus = VerificationStatus;
}
