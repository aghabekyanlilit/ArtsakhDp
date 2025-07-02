import {Component, computed, inject, signal} from '@angular/core';
import {PeopleService} from "../people.service";
import {toSignal} from "@angular/core/rxjs-interop";
import {MatCardModule} from "@angular/material/card";
import {TranslatePipe} from "@ngx-translate/core";
import {DatePipe, NgTemplateOutlet} from "@angular/common";
import {Gender} from "../../../web-api-client";
import {FileViewComponent} from "../../../shared/file-view/file-view.component";
import {MatDivider} from "@angular/material/divider";
import {MatIcon} from "@angular/material/icon";
import {ActivatedRoute} from "@angular/router";
import {AvatarService} from "../../../account/avatar.service";

@Component({
  selector: 'app-person-details',
  standalone: true,
  imports: [
    MatCardModule,
    TranslatePipe,
    DatePipe,
    FileViewComponent,
    MatDivider,
    MatIcon,
    NgTemplateOutlet
  ],
  templateUrl: './person-details.component.html',
  styleUrl: './person-details.component.css'
})
export class PersonDetailsComponent {
  #people = inject(PeopleService);
  #route = inject(ActivatedRoute);
  #avatar = inject(AvatarService);
  imageUrl = this.#avatar.imageUrl;

  // A signal holding the current user ID
  personId = signal(this.#route.snapshot.params['personId']); // You could change this based on routing or UI interaction

  // Use `computed` to trigger a new Observable fetch when ID changes
  private person$ = computed(() =>
    this.#people.getPersonDetails(this.personId())
  );

  // Convert the observable into a signal
  person = toSignal(this.person$(), {initialValue: null});

  protected readonly Gender = Gender;
}
