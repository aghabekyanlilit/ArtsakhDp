import { Component, DestroyRef, effect, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { MatCardModule } from '@angular/material/card';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { MatDivider } from '@angular/material/divider';
import { MatIcon } from '@angular/material/icon';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { PeopleService } from '../../admin/people/people.service';
import {
  Gender,
  RelationshipType,
  VerificationStatus,
  IdentityDocumentType,
} from '../../web-api-client';
import { MatButton } from '@angular/material/button';
import {
  catchError,
  combineLatest,
  delay,
  finalize,
  map,
  of,
  startWith,
  switchMap,
  tap,
} from 'rxjs';
import { HttpClient } from '@angular/common/http';
import { DomSanitizer, SafeUrl } from '@angular/platform-browser';
import { UserStateService } from '../../core/services/user-state.service';
import { MatTooltip } from '@angular/material/tooltip';
import { BreadcrumbService } from '../breadcrumb/breadcrumb.service';
import { VerificationStatusComponent } from '../verification-status/verification-status.component';
import { PageLoaderComponent } from '../page-loader/page-loader.component';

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
    MatTooltip,
    VerificationStatusComponent,
    PageLoaderComponent,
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
  loading = signal(false);

  ngOnInit() {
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

  personId = signal<string | null>(null);

  person = toSignal(
    combineLatest([
      this.#route.queryParamMap.pipe(map((params) => params.get('id'))),
      this.#route.paramMap.pipe(map((params) => params.get('personId'))),
      this.#translate.onLangChange.pipe(startWith(null)),
    ]).pipe(
      map(([id, personId]) => id ?? personId),
      tap((id) => {
        if (id) {
          this.personId.set(id);
          this.loading.set(true);
        }
      }),
      switchMap((id) =>
        this.#people.getPersonDetails(id).pipe(
          tap((res) => {
            if (!this.#route.snapshot.queryParamMap.get('fromPersonId')) {
              const fullName = `${res.firstName} ${res.lastName}`;
              this.#breadcrumb.setPersonName(fullName);
            }
          }),
          delay(1000),
          tap((res) => {
            if (!res.profilePhoto?.id) {
              this.loading.set(false);
            }
          }),
          catchError((err) => {
            this.loading.set(false);
            return of(null);
          }),
        ),
      ),
    ),
    { initialValue: null },
  );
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

      if (!person || !person.profilePhoto?.id) {
        this.loading.set(false);
        this.imageUrl.set(null);
        return;
      }

      this.loading.set(true);

      const photoId = person.profilePhoto.id;

      this.#http
        .get(`/api/FileMetadataEntries/download/${photoId}`, {
          responseType: 'blob',
        })
        .pipe(
          map((blob) => URL.createObjectURL(blob)),

          tap((blobUrl) => {
            this.imageUrl.set(this.#sanitizer.bypassSecurityTrustUrl(blobUrl));
          }),

          // ⬇️ ensure minimum loader time for image processing
          delay(1000),

          finalize(() => {
            this.loading.set(false);
          }),
        )
        .subscribe();
    }, { allowSignalWrites: true });
  }

  protected readonly Gender = Gender;
  protected readonly RelationshipType = RelationshipType;
  protected readonly IdentityDocumentType = IdentityDocumentType;
}
