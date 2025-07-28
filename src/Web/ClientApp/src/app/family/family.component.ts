import {Component, inject, signal} from '@angular/core';
import {MatCardModule} from "@angular/material/card";
import {MatButtonModule} from "@angular/material/button";
import {TranslateModule} from "@ngx-translate/core";
import {MatDivider} from "@angular/material/divider";
import {MatIcon} from "@angular/material/icon";
import {ActivatedRoute, Router} from "@angular/router";
import {PersonRelationshipsClient, RelationshipType} from "../web-api-client";
import {toSignal} from "@angular/core/rxjs-interop";
import {UsersClient} from "../auth-api-client";
import {LanguageSupportService} from "../core/services/language-support.service";
import {finalize} from "rxjs";
import {LoaderComponent} from "../shared/loader/loader.component";
import {DatePipe} from "@angular/common";

@Component({
  selector: 'app-family',
  standalone: true,
  imports: [
    MatCardModule, MatButtonModule, TranslateModule, MatDivider, MatIcon, DatePipe, LoaderComponent
  ],
  templateUrl: './family.component.html',
  styleUrl: './family.component.css'
})
export class FamilyComponent {

  #personRelationships = inject(PersonRelationshipsClient);
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);

  #user = inject(UsersClient);
  #languageService = inject(LanguageSupportService);
  isLoadingFamily = signal(true);
  isLoadingHead = signal(true);

  user = toSignal(
    this.#user.users_GetUserInfo(this.#languageService.currentLanguageEnum)
      .pipe(finalize(() => this.isLoadingHead.set(false))),
    {initialValue: null});

  familyMembers = toSignal(
    this.#personRelationships.personRelationships_GetFamilyMembers()
      .pipe(finalize(() => this.isLoadingFamily.set(false))),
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
    this.#router.navigate([id, 'update'], {relativeTo: this.#activatedRoute, queryParams: { toPersonId: this.user().personId}});
  }


  protected readonly RelationshipType = RelationshipType;
}
