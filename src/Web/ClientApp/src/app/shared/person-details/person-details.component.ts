import {Component, computed, effect, inject, signal} from '@angular/core';
import {toSignal} from "@angular/core/rxjs-interop";
import {MatCardModule} from "@angular/material/card";
import {TranslatePipe} from "@ngx-translate/core";
import {DatePipe, NgTemplateOutlet} from "@angular/common";
import {MatDivider} from "@angular/material/divider";
import {MatIcon} from "@angular/material/icon";
import {ActivatedRoute, RouterLink} from "@angular/router";
import {FileViewComponent} from "../file-view/file-view.component";
import {PeopleService} from "../../admin/people/people.service";
import {Gender} from "../../web-api-client";
import {MatButton} from "@angular/material/button";
import {map, tap} from "rxjs/operators";
import {HttpClient} from "@angular/common/http";
import {DomSanitizer, SafeUrl} from "@angular/platform-browser";
import {LoaderComponent} from "../loader/loader.component";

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
        NgTemplateOutlet,
        MatButton,
        RouterLink,
        LoaderComponent
    ],
  templateUrl: './person-details.component.html',
  styleUrl: './person-details.component.scss'
})
export class PersonDetailsComponent {
  #people = inject(PeopleService);
  #route = inject(ActivatedRoute);
  #http = inject(HttpClient);
  #sanitizer = inject(DomSanitizer);

  personId = signal(this.#route.snapshot.params['personId']); // You could change this based on routing or UI interaction

  private person$ = computed(() =>
    this.#people.getPersonDetails(this.personId())
  );
  person = toSignal(this.person$(), {initialValue: null});
  readonly imageUrl = signal<SafeUrl | null>(null);

  constructor() {
    effect(() => {
      const photoId = this.person().profilePhoto?.id;

      if (!photoId) return;

      this.#http.get(`/api/FileMetadataEntries/download/${photoId}`, {
        responseType: 'blob',
      }).pipe(
        map(blob => URL.createObjectURL(blob)),
        tap(blobUrl => {
          this.imageUrl.set(this.#sanitizer.bypassSecurityTrustUrl(blobUrl));
        })
      ).subscribe();
    });
  }
  protected readonly Gender = Gender;
}
