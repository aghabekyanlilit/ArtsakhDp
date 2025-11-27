import {Component, inject, input} from '@angular/core';
import {FamilyComponent} from "../../../family/family.component";
import {LostPropertiesListComponent} from "../../../shared/lost-properties-list/lost-properties-list.component";
import {ActivatedRoute} from "@angular/router";

@Component({
  selector: 'app-family-details',
  standalone: true,
  imports: [
    FamilyComponent,
    LostPropertiesListComponent
  ],
  templateUrl: './family-details.component.html',
  styleUrl: './family-details.component.css'
})
export class FamilyDetailsComponent {
  private route = inject(ActivatedRoute);
  id = input<string>();
  personId = this.route.parent?.snapshot.paramMap.get('personId');
}
