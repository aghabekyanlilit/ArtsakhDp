import {Component, inject} from '@angular/core';
import { MatCardModule} from "@angular/material/card";
import {MatButtonModule} from "@angular/material/button";
import {TranslateModule} from "@ngx-translate/core";
import {MatDivider} from "@angular/material/divider";
import {MatIcon} from "@angular/material/icon";
import {NgFor} from "@angular/common";
import {ActivatedRoute, Router} from "@angular/router";

@Component({
  selector: 'app-family',
  standalone: true,
  imports: [
    MatCardModule, MatButtonModule, TranslateModule, MatDivider, MatIcon
  ],
  templateUrl: './family.component.html',
  styleUrl: './family.component.css'
})
export class FamilyComponent {
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);

  public familyMembers =  [];

  addFamilyMember() {
    this.router.navigate(['family-member-form'], { relativeTo: this.activatedRoute });
  }

  navigateToHeadDataForm() {
    this.router.navigate(['head-data-form']);
  }
}
