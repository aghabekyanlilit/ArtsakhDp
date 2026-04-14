import { Component, DestroyRef, inject, Input, signal } from '@angular/core';
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {MatButtonModule} from "@angular/material/button";
import {MatTooltipModule} from "@angular/material/tooltip";
import {MovablePropertyResponse, MovablePropertyType,
    VerificationStatus
} from "../../web-api-client";
import {ActivatedRoute, Router} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap, delay, finalize} from "rxjs/operators";
import {EmptyViewComponent} from "../../shared/empty-view/empty-view.component";
import {
  MovablePropertyCardComponent
} from "../../shared/lost-property-cards/movable-property-card/movable-property-card.component";
import { LostPropertiesService } from "../lost-properties.service";
import { UserStateService } from '../../core/services/user-state.service';
import {LegalEntityCardComponent} from "../../shared/lost-property-cards/legal-entity-card/legal-entity-card.component";
import {PageLoaderComponent} from "../../shared/page-loader/page-loader.component";
import {NgTemplateOutlet} from "@angular/common";

@Component({
  selector: 'app-movable-properties',
  standalone: true,
  imports: [
    TranslatePipe,
    MatIcon,
    MatButtonModule,
    MatTooltipModule,
    EmptyViewComponent,
    MovablePropertyCardComponent,
    LegalEntityCardComponent,
    PageLoaderComponent,
    NgTemplateOutlet
  ],
  templateUrl: './movable-properties.component.html',
  styleUrl: './movable-properties.component.css'
})
export class MovablePropertiesComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly lostPropertiesService = inject(LostPropertiesService);
  private translate = inject(TranslateService);

  movableProperties = signal<MovablePropertyResponse[]>([]);
  coOwnedMovableProperties = signal<MovablePropertyResponse[]>([]);
  protected readonly MovablePropertyType = MovablePropertyType;
  user = inject(UserStateService).user;
  protected loading = signal(false);

  @Input() legalPersonId?: string;
  @Input() ownerPersonId?: string;
  ngOnInit() {
    this.loadMovableProperties();

    this.translate.onLangChange.pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(() => this.loadMovableProperties())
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

  addMovableProperty() {
    if (this.legalPersonId) {
      this.router.navigate(
        ['/lost-properties/movable-properties/new'],
        { queryParams: { legalPersonId: this.legalPersonId, ownerPersonId: this.ownerPersonId } }
      );
    } else {
      this.router.navigate(['new'], { relativeTo: this.activatedRoute });
    }
  }

  loadMovableProperties(){
    this.loading.set(true);
    this.lostPropertiesService.getUserMovableProperties(null, this.legalPersonId).pipe(
      tap(res => {
        this.movableProperties.set(res.filter(x => !x.isAttached));
        this.coOwnedMovableProperties.set(res.filter(x => x.isAttached));
      }),
      delay(1000),
      finalize(() => this.loading.set(false))
    ).subscribe();
  }

    protected readonly VerificationStatus = VerificationStatus;
}
