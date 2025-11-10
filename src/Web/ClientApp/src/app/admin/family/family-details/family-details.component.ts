import {Component, input} from '@angular/core';
import {FamilyComponent} from "../../../family/family.component";
import {LostPropertiesListComponent} from "../../../shared/lost-properties-list/lost-properties-list.component";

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
  id = input<string>();
}
