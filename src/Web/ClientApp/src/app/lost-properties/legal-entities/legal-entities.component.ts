import {ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {MatButtonModule} from "@angular/material/button";
import {CoOwnerComponent} from "../co-owner/co-owner.component";
import {FileViewComponent} from "../../shared/file-view/file-view.component";
import {MatCard, MatCardContent, MatCardTitle} from "@angular/material/card";
import {LegalPersonResponse, MovablePropertyType} from "../../web-api-client";
import {OrganizationType} from "../../core/enums/OrganizationType";
import {MatTabsModule} from '@angular/material/tabs';
import {EmptyViewComponent} from "../../shared/empty-view/empty-view.component";
import {ActivatedRoute, Router, RouterLink} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";

@Component({
  selector: 'app-legal-entities',
  standalone: true,
  imports: [
    TranslatePipe,
    MatIcon,
    MatButtonModule,
    CoOwnerComponent,
    FileViewComponent,
    MatCard,
    MatCardContent,
    MatCardTitle,
    MatTabsModule,
    EmptyViewComponent,
    RouterLink
  ],
  templateUrl: './legal-entities.component.html',
  styleUrl: './legal-entities.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class LegalEntitiesComponent implements OnInit{
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  readonly destroyRef = inject(DestroyRef);
  protected readonly MovablePropertyType = MovablePropertyType;
  protected readonly OrganizationType = OrganizationType;
  legalEntities = signal<LegalPersonResponse[]>([]);

  ngOnInit() {
    this.activatedRoute.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((res: any) => res.data as LegalPersonResponse[]),
      tap(res=>{
        this.legalEntities.set(res);
      }),
    ).subscribe();
  }

  addLegalEntity(){
    this.router.navigate(['new'], { relativeTo: this.activatedRoute });
  }

  addBuilding() {}
  addLandPlot() {}
  addMovableProperty() {}
}
