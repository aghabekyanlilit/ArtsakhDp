import {Component, input} from '@angular/core';
import {LostPropertiesListComponent} from "../../../../shared/lost-properties-list/lost-properties-list.component";

@Component({
  selector: 'app-co-owners-properties',
  standalone: true,
  imports: [
    LostPropertiesListComponent
  ],
  templateUrl: './co-owners-properties.component.html',
  styleUrl: './co-owners-properties.component.css'
})
export class CoOwnersPropertiesComponent {
  id = input<string>();
}
