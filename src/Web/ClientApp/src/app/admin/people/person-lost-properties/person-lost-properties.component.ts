import {Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {TranslateModule} from "@ngx-translate/core";
import {ActivatedRoute} from "@angular/router";
import {LostPropertiesListComponent} from "../../../shared/lost-properties-list/lost-properties-list.component";
import {PeopleService} from "../people.service";
import {BreadcrumbService} from "../../../shared/breadcrumb/breadcrumb.service";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {tap} from "rxjs/operators";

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
export class PersonLostPropertiesComponent implements OnInit{
  #route = inject(ActivatedRoute);
  #people = inject(PeopleService);
  #breadcrumb = inject(BreadcrumbService);
  #destroyRef = inject(DestroyRef);
  personId = signal(this.#route.snapshot.params['personId']);

  ngOnInit() {
    this.#people.getPersonDetails(this.personId()).pipe(
      takeUntilDestroyed(this.#destroyRef),
      tap(res => {
        const fullName = `${res.firstName} ${res.lastName}`;
        this.#breadcrumb.setPersonName(fullName)
      })
    ).subscribe()
  }
}
