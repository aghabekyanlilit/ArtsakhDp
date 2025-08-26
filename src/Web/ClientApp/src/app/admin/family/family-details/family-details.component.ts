import {Component, input} from '@angular/core';
import {FamilyComponent} from "../../../family/family.component";
import {PersonLostPropertiesComponent} from "../../people/person-lost-properties/person-lost-properties.component";

@Component({
  selector: 'app-family-details',
  standalone: true,
  imports: [
    FamilyComponent,
    PersonLostPropertiesComponent
  ],
  templateUrl: './family-details.component.html',
  styleUrl: './family-details.component.css'
})
export class FamilyDetailsComponent {
  id = input<string>();
}
