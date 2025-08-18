import {Component, DestroyRef, inject} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {MatButtonModule} from "@angular/material/button";
import {CoOwnerComponent} from "../co-owner/co-owner.component";
import {FileViewComponent} from "../../shared/file-view/file-view.component";
import {MatCard, MatCardContent, MatCardTitle} from "@angular/material/card";
import {LandResponse, MovablePropertyResponse, MovablePropertyType} from "../../web-api-client";
import {FileSizePipe} from "../../shared/file-view/file-size.pipe";
import {ActivatedRoute, Router, RouterLink} from "@angular/router";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {DatePipe} from "@angular/common";

@Component({
  selector: 'app-movable-properties',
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
        FileSizePipe,
        RouterLink,
        DatePipe
    ],
  templateUrl: './movable-properties.component.html',
  styleUrl: './movable-properties.component.css'
})
export class MovablePropertiesComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  movableProperties: MovablePropertyResponse[] = [];
  protected readonly MovablePropertyType = MovablePropertyType;

  ngOnInit() {
    this.activatedRoute.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((res: any) => res.data as MovablePropertyResponse[]),
      tap(res=>{
        this.movableProperties = res;
      }),
    ).subscribe();
  }

  addMovableProperty() {
    this.router.navigate(['new'], { relativeTo: this.activatedRoute });
  }
}
