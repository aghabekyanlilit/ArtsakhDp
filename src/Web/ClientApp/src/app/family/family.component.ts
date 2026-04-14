import { Component, DestroyRef, inject, input, OnInit, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { MatDivider } from '@angular/material/divider';
import { MatIcon } from '@angular/material/icon';
import { ActivatedRoute, Router } from '@angular/router';
import {
  PersonRelationshipsClient,
  RelationshipType,
  VerificationStatus,
  NotEditableReason,
  FamilyParticipationResponse,
  FamilyPageResponse,
  FamilyMemberResponse,
  InformationType,
  ActionType,
} from '../web-api-client';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { concatMap, delay, filter, finalize, merge, of, Subject } from 'rxjs';
import { DatePipe, NgClass, NgIf } from '@angular/common';
import { MatTooltip } from '@angular/material/tooltip';
import { MatDialog } from '@angular/material/dialog';
import { UpdateRelationshipTypeDialogComponent } from './update-relationship-type-dialog/update-relationship-type-dialog.component';
import { catchError, switchMap, tap } from 'rxjs/operators';
import { SnackbarService } from '../core/services/snackbar.service';
import { UserStateService } from '../core/services/user-state.service';
import { VerificationStatusComponent } from '../shared/verification-status/verification-status.component';
import { ConfirmDialogComponent } from '../shared/confirm-dialog/confirm-dialog.component';
import { BreadcrumbService } from '../shared/breadcrumb/breadcrumb.service';
import { LanguageSupportService } from '../core/services/language-support.service';
import { PageLoaderComponent } from '../shared/page-loader/page-loader.component';

@Component({
  selector: 'app-family',
  standalone: true,
  imports: [
    MatCardModule,
    MatButtonModule,
    TranslateModule,
    MatDivider,
    MatIcon,
    DatePipe,
    MatTooltip,
    NgIf,
    VerificationStatusComponent,
    NgClass,
    PageLoaderComponent,
  ],
  templateUrl: './family.component.html',
  styleUrl: './family.component.css',
})
export class FamilyComponent implements OnInit {
  #personRelationships = inject(PersonRelationshipsClient);
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  #destroy = inject(DestroyRef);
  #snackbar = inject(SnackbarService);
  #dialog = inject(MatDialog);
  #translate = inject(TranslateService);
  #breadcrumb = inject(BreadcrumbService);
  #languageSupport = inject(LanguageSupportService);

  isLoading = signal(true);
  readonly refreshFamilyMembers$ = new Subject<void>();
  id = input<string>();
  user = inject(UserStateService).user;
  family = signal<FamilyPageResponse>(null);
  participantsInOtherFamilies = signal<FamilyParticipationResponse[]>([]);

  ngOnInit() {
    merge(of(void 0), this.#translate.onLangChange, this.refreshFamilyMembers$)
      .pipe(
        takeUntilDestroyed(this.#destroy),
        tap(() => this.isLoading.set(true)),
        switchMap(() => {
          const lang = !this.isCustomer ? this.#languageSupport.currentLanguageEnum : undefined;

          return this.#personRelationships
            .personRelationships_GetFamilyPage(this.id() ?? null, lang)
            .pipe(
              tap((res) => {
                this.family.set(res);
                const fullName = `${res.head.firstName} ${res.head.lastName}`;
                this.#breadcrumb.setPersonName(fullName);
              }),
              concatMap(() =>
                this.#personRelationships.personRelationships_GetPersonFamilyParticipations(
                  this.id() ?? null,
                ),
              ),
              tap((res) => {
                this.participantsInOtherFamilies.set(res);
              }),
              catchError((error) => {
                this.#snackbar.error(error.code);
                return of(null);
              }),
              delay(1000),
              finalize(() => this.isLoading.set(false)),
            );
        }),
      )
      .subscribe();
  }

  get isCustomer() {
    return this.user()?.roles.includes('Customer');
  }
  get isAdmin() {
    return (
      this.user()?.roles.includes('Admin') ||
      this.user()?.roles.includes('SuperAdmin') ||
      this.user()?.roles.includes('Coordinator')
    );
  }

  get hasEditPermission() {
    return (
      this.user()?.permissions.some(
        (p) =>
          p.informationType == InformationType.Person && p.actionTypes.includes(ActionType.Edit),
      ) || this.user()?.roles.includes('SuperAdmin')
    );
  }

  get hasCustomerEditPermission() {
    return (
      this.user()?.verificationStatus != VerificationStatus.Rejected &&
      this.user()?.verificationStatus != VerificationStatus.InProgress &&
      this.user()?.verificationStatus != VerificationStatus.UnderReview
    );
  }

  addFamilyMember() {
    if (this.isCustomer) {
      this.#router.navigate(['family-member-form'], { relativeTo: this.#activatedRoute });
    } else {
      const fromPersonId = this.id();

      this.#router.navigate(['family-member-form'], {
        queryParams: { fromPersonId },
        relativeTo: this.#activatedRoute,
      });
    }
  }

  navigateToHeadDataForm() {
    this.#router.navigate(['head-data-form'], {
      queryParams: this.id() ? { id: this.id() } : {},
      relativeTo: this.#activatedRoute,
    });
  }

  navigateToHeadBasicInfo() {
    this.#router.navigate(['member-details'], { relativeTo: this.#activatedRoute });
  }

  viewDetails(id: string) {
    console.log(id);
    if (this.isCustomer || this.family().head.id == id) {
      this.#router.navigate(['member-details'], {
        queryParams: { id: id },
        relativeTo: this.#activatedRoute,
      });
    } else {
      this.#router.navigate(['member-details'], {
        queryParams: { id: id, fromPersonId: this.id() },
        relativeTo: this.#activatedRoute,
      });
    }
  }

  updateFamilyMember(toPersonId: string) {
    if (this.isCustomer) {
      this.#router.navigate(['update', toPersonId], {
        relativeTo: this.#activatedRoute,
      });
    } else {
      const fromPersonId = this.id();

      this.#router.navigate(['update', toPersonId], {
        queryParams: { fromPersonId },
        relativeTo: this.#activatedRoute,
      });
    }
  }

  updateRelationshipType(member: any) {
    const dialogRef = this.#dialog.open(UpdateRelationshipTypeDialogComponent, {
      data: {
        fromPersonId: this.id(),
        toPersonId: member.id,
        relationshipType: member.relationshipType,
      },
    });
    dialogRef
      .afterClosed()
      .pipe(
        takeUntilDestroyed(this.#destroy),
        filter((res) => !!res),
        tap((_) => this.refreshFamilyMembers$.next()),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  deleteMember(member: FamilyMemberResponse) {
    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant('family.deleteWarningMessage', {
      name: member.firstName + ' ' + member.lastName,
    });

    dialogRef
      .afterClosed()
      .pipe(
        takeUntilDestroyed(this.#destroy),
        filter((res) => !!res),
        concatMap(() =>
          this.#personRelationships.personRelationships_DeletePersonRelationship(
            member.personRelationshipId,
          ),
        ),
        tap((res) => {
          this.family().members = this.family().members.filter((m) => m.id !== member.id);
        }),
      )
      .subscribe();
  }

  protected readonly RelationshipType = RelationshipType;
  protected readonly VerificationStatus = VerificationStatus;
  protected readonly NotEditableReason = NotEditableReason;
}
