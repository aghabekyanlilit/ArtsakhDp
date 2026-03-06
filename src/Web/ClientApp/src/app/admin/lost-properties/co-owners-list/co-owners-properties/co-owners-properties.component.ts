import { Component, DestroyRef, inject, input, OnInit, signal } from '@angular/core';
import { LostPropertiesListComponent } from '../../../../shared/lost-properties-list/lost-properties-list.component';
import { PeopleService } from '../../../people/people.service';
import { BreadcrumbService } from '../../../../shared/breadcrumb/breadcrumb.service';
import { ActivatedRoute } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { tap } from 'rxjs/operators';

@Component({
  selector: 'app-co-owners-properties',
  standalone: true,
  imports: [LostPropertiesListComponent],
  templateUrl: './co-owners-properties.component.html',
  styleUrl: './co-owners-properties.component.css',
})
export class CoOwnersPropertiesComponent implements OnInit {
  #destroyRef = inject(DestroyRef);
  #people = inject(PeopleService);
  #breadcrumb = inject(BreadcrumbService);
  id = input<string>();

  ngOnInit() {
    this.#people
      .getPersonDetails(this.id())
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((res) => {
          console.log(res);
          const fullName = `${res.firstName} ${res.lastName}`;
          this.#breadcrumb.setPersonName(fullName);
        }),
      )
      .subscribe();
  }
}
