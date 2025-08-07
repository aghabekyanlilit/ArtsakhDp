import {Component, DestroyRef, inject, signal} from '@angular/core';
import {MatCardModule} from "@angular/material/card";
import {MatButtonModule} from "@angular/material/button";
import {TranslateModule} from "@ngx-translate/core";
import {MatDivider} from "@angular/material/divider";
import {MatIcon} from "@angular/material/icon";
import {ActivatedRoute, Router} from "@angular/router";
import {
  PersonRelationshipsClient,
  RelationshipType,
} from "../web-api-client";
import {takeUntilDestroyed, toSignal} from "@angular/core/rxjs-interop";
import {UsersClient} from "../auth-api-client";
import {LanguageSupportService} from "../core/services/language-support.service";
import {filter, finalize, of, Subject} from "rxjs";
import {LoaderComponent} from "../shared/loader/loader.component";
import {DatePipe, NgForOf, NgIf} from "@angular/common";
import {MatTooltip} from "@angular/material/tooltip";
import {MatDialog} from "@angular/material/dialog";
import {
  UpdateRelationshipTypeDialogComponent
} from "./update-relationship-type-dialog/update-relationship-type-dialog.component";
import {catchError, switchMap, tap} from "rxjs/operators";
import {SnackbarService} from "../core/services/snackbar.service";

@Component({
  selector: 'app-family',
  standalone: true,
  imports: [
    MatCardModule, MatButtonModule, TranslateModule, MatDivider, MatIcon, DatePipe, LoaderComponent, MatTooltip, NgIf, NgForOf
  ],
  templateUrl: './family.component.html',
  styleUrl: './family.component.css'
})
export class FamilyComponent {

  #personRelationships = inject(PersonRelationshipsClient);
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  #destroy = inject(DestroyRef);
  #snackbar = inject(SnackbarService);

  #user = inject(UsersClient);
  #languageService = inject(LanguageSupportService);
  #dialog = inject(MatDialog);
  isLoadingFamily = signal(true);
  isLoadingHead = signal(true);
  readonly refreshFamilyMembers$ = new Subject<void>();

  user = toSignal(
    this.#user.users_GetUserInfo(this.#languageService.currentLanguageEnum)
      .pipe(finalize(() => this.isLoadingHead.set(false))),
    {initialValue: null});

  constructor() {
    this.refreshFamilyMembers$.next()
  }

  protected readonly familyMembers = toSignal(
    this.refreshFamilyMembers$.pipe(
      tap(_ => this.isLoadingFamily.set(true)),
      switchMap(() =>
        this.#personRelationships
          .personRelationships_GetFamilyMembers().pipe(
          catchError(error => {
            this.#snackbar.error(error.code);
            return of(null);
          }),
          finalize(() => this.isLoadingFamily.set(false)),
        )
      ),
    ),
    {initialValue: null}
  );

  addFamilyMember() {
    this.#router.navigate(['family-member-form'], {relativeTo: this.#activatedRoute});
  }

  navigateToHeadDataForm() {
    this.#router.navigate(['head-data-form']);
  }

  navigateToHeadBasicInfo() {
    this.#router.navigate(['basic-info']);
  }

  viewDetails(id: string) {
    this.#router.navigate([id], {relativeTo: this.#activatedRoute});
  }

  updateFamilyMember(id: string) {
    this.#router.navigate([id, 'update'], {
      relativeTo: this.#activatedRoute,
      queryParams: {toPersonId: this.user().personId}
    });
  }

  updateRelationshipType(member: any) {
    const dialogRef = this.#dialog.open(UpdateRelationshipTypeDialogComponent, {
      data: {
        toPersonId: member.id,
        relationshipType: member.relationshipType
      },
    });
    dialogRef.afterClosed().pipe(
      takeUntilDestroyed(this.#destroy),
      filter(res => !!res),
      tap(_ => this.refreshFamilyMembers$.next()),
      finalize(() => this.isLoadingFamily.set(false))
    ).subscribe();
  }

  protected readonly RelationshipType = RelationshipType;
}
