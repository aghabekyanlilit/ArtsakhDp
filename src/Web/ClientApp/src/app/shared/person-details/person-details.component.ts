import { Component, computed, DestroyRef, effect, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { MatCardModule } from '@angular/material/card';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { MatDivider } from '@angular/material/divider';
import { MatIcon } from '@angular/material/icon';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { PeopleService } from '../../admin/people/people.service';
import { Gender, RelationshipType, VerificationStatus } from '../../web-api-client';
import { MatButton } from '@angular/material/button';
import { map, tap } from 'rxjs/operators';
import { HttpClient } from '@angular/common/http';
import { DomSanitizer, SafeUrl } from '@angular/platform-browser';
import { LoaderComponent } from '../loader/loader.component';
import { UserStateService } from '../../core/services/user-state.service';
import { MatTooltip } from '@angular/material/tooltip';
import { BreadcrumbService } from '../breadcrumb/breadcrumb.service';
import { concatMap } from 'rxjs';
import { VerificationStatusComponent } from '../verification-status/verification-status.component';

@Component({
  selector: 'app-person-details',
  standalone: true,
  imports: [
    MatCardModule,
    TranslatePipe,
    DatePipe,
    MatDivider,
    MatIcon,
    NgTemplateOutlet,
    MatButton,
    RouterLink,
    LoaderComponent,
    MatTooltip,
    VerificationStatusComponent,
  ],
  templateUrl: './person-details.component.html',
  styleUrl: './person-details.component.scss',
})
export class PersonDetailsComponent implements OnInit {
  #destroyRef = inject(DestroyRef);
  #people = inject(PeopleService);
  #router = inject(Router);
  #route = inject(ActivatedRoute);
  #translate = inject(TranslateService);
  #http = inject(HttpClient);
  #sanitizer = inject(DomSanitizer);
  #breadcrumb = inject(BreadcrumbService);
  user = inject(UserStateService).user;

  ngOnInit() {
    this.#translate.onLangChange
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        concatMap((_) => {
          this.#router.navigated = false;
          return this.#router.navigate([], { queryParams: this.#route.snapshot.queryParams });
        }),
      )
      .subscribe();

    if (this.#route.snapshot.queryParamMap.get('fromPersonId'))
      this.#people
        .getPersonDetails(this.#route.snapshot.queryParamMap.get('fromPersonId'))
        .pipe(
          takeUntilDestroyed(this.#destroyRef),
          tap((res) => {
            const fullName = `${res.firstName} ${res.lastName}`;
            this.#breadcrumb.setPersonName(fullName);
          }),
        )
        .subscribe();
  }

  personId = computed(
    () =>
      this.#route.snapshot.queryParamMap.get('id') ?? this.#route.snapshot.paramMap.get('personId'),
  );

  private person$ = computed(() =>
    this.#people.getPersonDetails(this.personId()).pipe(
      tap((res) => {
        if (!this.#route.snapshot.queryParamMap.get('fromPersonId')) {
          const fullName = `${res.firstName} ${res.lastName}`;
          this.#breadcrumb.setPersonName(fullName);
        }
      }),
    ),
  );
  person = toSignal(this.person$(), { initialValue: null });
  readonly imageUrl = signal<SafeUrl | null>(null);

  get hasCustomerEditPermission() {
    return (
      this.user()?.roles.includes('Customer') &&
      this.user()?.verificationStatus != VerificationStatus.Rejected &&
      this.user()?.verificationStatus != VerificationStatus.InProgress &&
      this.user()?.verificationStatus != VerificationStatus.UnderReview
    );
  }

  get isEmployee() {
    return !this.user()?.roles.includes('Customer');
  }

  constructor() {
    effect(() => {
      const person = this.person();
      if (!person || !person.profilePhoto) return;

      const photoId = person.profilePhoto.id;

      if (!photoId) return;

      this.#http
        .get(`/api/FileMetadataEntries/download/${photoId}`, {
          responseType: 'blob',
        })
        .pipe(
          map((blob) => URL.createObjectURL(blob)),
          tap((blobUrl) => {
            this.imageUrl.set(this.#sanitizer.bypassSecurityTrustUrl(blobUrl));
          }),
        )
        .subscribe();
    });
  }
  protected readonly Gender = Gender;
  protected readonly RelationshipType = RelationshipType;
}
