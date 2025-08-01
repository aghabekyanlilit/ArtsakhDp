import {Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatButton, MatMiniFabButton} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {MatCardModule} from "@angular/material/card";
import {
  BuildingResponse,
  BuildingType, PaginatedListOfBuildingResponse,
  PaginatedListOfPersonForNotificationResponse,
  PersonForNotificationResponse
} from "../../web-api-client";
import {FileViewComponent} from "../../shared/file-view/file-view.component";
import {CoOwnerComponent} from "../co-owner/co-owner.component";
import {ActivatedRoute, Router, RouterLink} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {MatTableDataSource} from "@angular/material/table";
import {finalize} from "rxjs";

@Component({
  selector: 'app-buildings',
  standalone: true,
  imports: [
    TranslatePipe,
    MatButton,
    MatIcon,
    MatCardModule,
    MatMiniFabButton,
    FileViewComponent,
    CoOwnerComponent,
    RouterLink
  ],
  templateUrl: './buildings.component.html',
  styleUrl: './buildings.component.css'
})
export class BuildingsComponent implements OnInit{
  readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  protected readonly BuildingType = BuildingType;
  buildings = signal<BuildingResponse[]>([]);

  ngOnInit() {
    this.activatedRoute.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((res: any) => res.data as BuildingResponse[]),
      tap(res=>{
        this.buildings.set(res);
      }),
    ).subscribe();
  }

  addBuilding() {
    this.router.navigate(['new'], { relativeTo: this.activatedRoute });
  }
}
