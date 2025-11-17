import { Component, DestroyRef, inject, Input, signal } from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {MatButtonModule} from "@angular/material/button";import {MovablePropertyResponse, MovablePropertyType,
    VerificationStatus
} from "../../web-api-client";
import {ActivatedRoute, Router} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {EmptyViewComponent} from "../../shared/empty-view/empty-view.component";
import {
  MovablePropertyCardComponent
} from "../../shared/lost-property-cards/movable-property-card/movable-property-card.component";
import { LostPropertiesService } from "../lost-properties.service";
import { UserStateService } from '../../core/services/user-state.service';
import {LegalEntityCardComponent} from "../../shared/lost-property-cards/legal-entity-card/legal-entity-card.component";

@Component({
  selector: 'app-movable-properties',
  standalone: true,
  imports: [
    TranslatePipe,
    MatIcon,
    MatButtonModule,
    EmptyViewComponent,
    MovablePropertyCardComponent,
    LegalEntityCardComponent
  ],
  templateUrl: './movable-properties.component.html',
  styleUrl: './movable-properties.component.css'
})
export class MovablePropertiesComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly lostPropertiesService = inject(LostPropertiesService);

  movableProperties = signal<MovablePropertyResponse[]>([]);
  coOwnedMovableProperties = signal<MovablePropertyResponse[]>([]);
  protected readonly MovablePropertyType = MovablePropertyType;
  user = inject(UserStateService).user;

  @Input() legalPersonId?: string;
  @Input() ownerPersonId?: string;
  ngOnInit() {
    if (this.legalPersonId) {
      this.lostPropertiesService.getUserMovableProperties(null, this.legalPersonId).pipe(
        tap(res => {
          this.movableProperties.set(res.filter(x => !x.isAttached));
          this.coOwnedMovableProperties.set(res.filter(x => x.isAttached));
        })
      ).subscribe();
    }
    else {
      this.activatedRoute.data.pipe(
        takeUntilDestroyed(this.destroyRef),
        map((res: any) => res.data as MovablePropertyResponse[]),
        tap(res => {
          this.movableProperties.set(res.filter(x => !x.isAttached));
          this.coOwnedMovableProperties.set(res.filter(x => x.isAttached));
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

    protected readonly VerificationStatus = VerificationStatus;
}
