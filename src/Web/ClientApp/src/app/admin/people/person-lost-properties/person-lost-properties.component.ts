import {Component, inject, signal} from '@angular/core';
import {TranslateModule} from "@ngx-translate/core";
import {ActivatedRoute} from "@angular/router";
import {LostPropertiesListComponent} from "../../../shared/lost-properties-list/lost-properties-list.component";

@Component({
  selector: 'app-person-lost-properties',
  standalone: true,
  imports: [
    TranslateModule,
    LostPropertiesListComponent,
  ],
  templateUrl: './person-lost-properties.component.html',
  styleUrl: './person-lost-properties.component.css'
})
export class PersonLostPropertiesComponent {
  #route = inject(ActivatedRoute);
  personId = signal(this.#route.snapshot.params['personId']);
}
