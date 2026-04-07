import { Injectable, signal } from "@angular/core";
import { ActionType, InformationType, Language, UserInfoResponse } from "../../web-api-client";
import { LanguageSupportService } from "./language-support.service";

@Injectable({ providedIn: 'root' })
export class UserStateService {
  private readonly _user = signal<UserInfoResponse | null>(null);
  user = this._user.asReadonly();

  constructor(private languageService: LanguageSupportService) { }

  setUser(user: UserInfoResponse | null) {
    this._user.set(user);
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

    const langString = this.languageService.convertEnumToString(language);
    this.languageService.currentLanguage = langString;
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
