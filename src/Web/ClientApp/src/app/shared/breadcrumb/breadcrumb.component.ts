import { Component } from '@angular/core';
import {BreadcrumbService} from "./breadcrumb.service";
import {AsyncPipe, NgForOf, NgIf} from "@angular/common";
import {RouterLink} from "@angular/router";
import {MatIcon} from "@angular/material/icon";
import {MatIconButton} from "@angular/material/button";
import {TranslatePipe} from "@ngx-translate/core";

@Component({
  selector: 'app-breadcrumb',
  standalone: true,
  imports: [
    NgIf,
    AsyncPipe,
    RouterLink,
    NgForOf,
    MatIcon,
    MatIconButton,
    TranslatePipe
  ],
  templateUrl: './breadcrumb.component.html',
  styleUrl: './breadcrumb.component.css'
})
export class BreadcrumbComponent {
  breadcrumbs$ = this.breadcrumbService.breadcrumbs$;

  constructor(private breadcrumbService: BreadcrumbService) {}
}
