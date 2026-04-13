import { inject, Injectable, signal } from "@angular/core";
import { ActionType, InformationType, Language, UserInfoResponse, UsersClient } from "../../web-api-client";
import { LanguageSupportService } from "./language-support.service";
import { Observable, shareReplay, tap } from "rxjs";

@Injectable({ providedIn: 'root' })
export class UserStateService {
  private readonly _user = signal<UserInfoResponse | null>(null);
  user = this._user.asReadonly();

  #usersClient = inject(UsersClient);
  #languageService = inject(LanguageSupportService);
  #userData$?: Observable<UserInfoResponse>;

  constructor() { }

  setUser(user: UserInfoResponse | null) {
    this._user.set(user);
    if (!user) {
      this.#userData$ = undefined;
    }
  }

  loadUser(): Observable<UserInfoResponse> {
    if (this.#userData$) {
      return this.#userData$;
    }

    this.#userData$ = this.#usersClient.users_GetUserInfo(this.#languageService.currentLanguageEnum).pipe(
      tap((user) => this.setUser(user)),
      shareReplay(1),
    );

    return this.#userData$;
  }

  updateName(firstName: string, lastName: string) {
    const current = this._user();
    if (!current) return;

    this._user.set({ ...current, firstName, lastName } as UserInfoResponse);
  }

  updateLanguage(language: Language) {
    const current = this._user();
    if (!current) return;

    this._user.set({ ...current, preferredLanguage: language } as UserInfoResponse);

    const langString = this.#languageService.convertEnumToString(language);
    this.#languageService.currentLanguage = langString;
  }

  hasEditPermission(type: InformationType): boolean {
    const user = this.user();
    if (!user) return false;

    return (
      user.permissions.some(
        (p) => p.actionTypes.includes(ActionType.Edit) && p.informationType === type,
      ) || user.roles.includes('SuperAdmin')
    );
  }
}
