import {Component, DestroyRef, inject, input, OnInit, signal} from '@angular/core';
import {MatCardModule} from "@angular/material/card";
import {MatButtonModule} from "@angular/material/button";
import {TranslateModule} from "@ngx-translate/core";
import {MatDivider} from "@angular/material/divider";
import {MatIcon} from "@angular/material/icon";
import {ActivatedRoute, Router} from "@angular/router";
import {
  PersonRelationshipsClient,
  RelationshipType,
  VerificationStatus,
  NotEditableReason
} from "../web-api-client";
import {takeUntilDestroyed, toSignal} from "@angular/core/rxjs-interop";
import {ActionType, InformationType, UsersClient} from "../auth-api-client";
import {LanguageSupportService} from "../core/services/language-support.service";
import {filter, finalize, of, Subject} from "rxjs";
import {LoaderComponent} from "../shared/loader/loader.component";
import {DatePipe, NgClass, NgForOf, NgIf} from "@angular/common";
import {MatTooltip} from "@angular/material/tooltip";
import {MatDialog} from "@angular/material/dialog";
import {
  UpdateRelationshipTypeDialogComponent
} from "./update-relationship-type-dialog/update-relationship-type-dialog.component";
import {catchError, switchMap, tap} from "rxjs/operators";
import {SnackbarService} from "../core/services/snackbar.service";
import {UserStateService} from "../core/services/user-state.service";
import { HasPermissionDirective } from '../core/directives/permissions/has-permission.directive';
import {VerificationStatusComponent} from "../shared/verification-status/verification-status.component";

@Component({
  selector: 'app-family',
  standalone: true,
  imports: [
    MatCardModule, MatButtonModule, TranslateModule, MatDivider, MatIcon, DatePipe, LoaderComponent, MatTooltip, NgIf, NgForOf,
    HasPermissionDirective, VerificationStatusComponent, NgClass
  ],
  templateUrl: './family.component.html',
  styleUrl: './family.component.css'
})
export class FamilyComponent implements OnInit{
  #personRelationships = inject(PersonRelationshipsClient);
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  #destroy = inject(DestroyRef);
  #snackbar = inject(SnackbarService);
  #dialog = inject(MatDialog);
  isLoading = signal(true);
  readonly refreshFamilyMembers$ = new Subject<void>();
  id = input<string>();
  user = inject(UserStateService).user;

  ngOnInit(){
    this.refreshFamilyMembers$.next();
  }

  get isCustomer() {
    return this.user()?.roles.includes('Customer');
  }
  get isAdmin(){
    return this.user()?.roles.includes('Admin') || this.user()?.roles.includes('SuperAdmin')
      || this.user()?.roles.includes('Coordinator');
  }

  get hasEditPermission(){
    return this.user()?.permissions.some(p => p.informationType == InformationType.Person
      && p.actionTypes.includes(ActionType.Edit)) || this.user()?.roles.includes('SuperAdmin')
  }

  get hasCustomerEditPermission(){
    return this.user()?.verificationStatus != VerificationStatus.Rejected
      && this.user()?.verificationStatus != VerificationStatus.InProgress
      && this.user()?.verificationStatus != VerificationStatus.UnderReview
  }

  protected readonly family = toSignal(
    this.refreshFamilyMembers$.pipe(
      tap(_ => this.isLoading.set(true)),
      switchMap(() =>
        this.#personRelationships.personRelationships_GetFamilyPage(this.id() ?? null).pipe(
        catchError(error => {
          this.#snackbar.error(error.code);
          return of(null);
        }),
        finalize(() => this.isLoading.set(false)),
      )),
    ), {initialValue: null}
  );

  addFamilyMember() {
    if (this.isCustomer) {
      this.#router.navigate(['family-member-form'], {relativeTo: this.#activatedRoute});
    }
    else{
      const fromPersonId = this.id();

      this.#router.navigate(['family/family-member-form'], {
        queryParams: { fromPersonId }
      });
    }
  }

  navigateToHeadDataForm() {
    this.#router.navigate(['head-data-form'], {
      queryParams: this.id() ? { id: this.id() } : {}
    });
  }

  navigateToHeadBasicInfo() {
    this.#router.navigate(['person-details']);
  }

  viewDetails(id: string) {
    this.#router.navigate(['person-details'], {
      queryParams: { id }
    });
  }

  updateFamilyMember(toPersonId: string) {
    if (this.isCustomer) {
      this.#router.navigate([toPersonId, 'update'], {
        relativeTo: this.#activatedRoute
      });
    } else {
      const fromPersonId = this.id();

      this.#router.navigate(['family', toPersonId, 'update'], {
        queryParams: { fromPersonId }
      });
    }
  }


  updateRelationshipType(member: any) {
    const dialogRef = this.#dialog.open(UpdateRelationshipTypeDialogComponent, {
      data: {
        fromPersonId: this.id(),
        toPersonId: member.id,
        relationshipType: member.relationshipType
      },
    });
    dialogRef.afterClosed().pipe(
      takeUntilDestroyed(this.#destroy),
      filter(res => !!res),
      tap(_ => this.refreshFamilyMembers$.next()),
      finalize(() => this.isLoading.set(false))
    ).subscribe();
  }

  protected readonly RelationshipType = RelationshipType;
  protected readonly VerificationStatus = VerificationStatus;
  protected readonly NotEditableReason = NotEditableReason;
}
