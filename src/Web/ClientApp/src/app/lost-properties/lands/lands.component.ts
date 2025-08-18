import {Component, DestroyRef, inject, OnInit} from '@angular/core';
import {MatButton, MatMiniFabButton} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {TranslatePipe} from "@ngx-translate/core";
import {CoOwnerComponent} from "../co-owner/co-owner.component";
import {FileViewComponent} from "../../shared/file-view/file-view.component";
import {MatCard, MatCardContent, MatCardTitle} from "@angular/material/card";
import {BuildingType, LandResponse, LandType} from "../../web-api-client";
import {ActivatedRoute, Router, RouterLink} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {EmptyViewComponent} from "../../shared/empty-view/empty-view.component";

@Component({
  selector: 'app-lands',
  standalone: true,
  imports: [
    MatButton,
    MatIcon,
    TranslatePipe,
    CoOwnerComponent,
    MatCard,
    MatCardContent,
    MatCardTitle,
    MatMiniFabButton,
    RouterLink,
    EmptyViewComponent
  ],
  templateUrl: './lands.component.html',
  styleUrl: './lands.component.css'
})
export class LandsComponent implements OnInit{
  readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  protected readonly BuildingType = BuildingType;
  protected readonly LandType = LandType;
  landPlots: LandResponse[] = [];

  ngOnInit() {
    this.activatedRoute.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((res: any) => res.data as LandResponse[]),
      tap(res=>{
        this.landPlots = res;
      }),
    ).subscribe();
  }

  addLandPlot() {
    this.router.navigate(['new'], { relativeTo: this.activatedRoute });
  }
}
