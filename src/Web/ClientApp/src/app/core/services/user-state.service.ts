import { Injectable, signal } from "@angular/core";
import { UserInfoResponse } from "../../auth-api-client";
import { Language } from "../../web-api-client";
import { LanguageSupportService } from "./language-support.service";

@Injectable({ providedIn: 'root' })
export class UserStateService {
  private readonly _user = signal<UserInfoResponse | null>(null);
  user = this._user.asReadonly();

  constructor(private languageService: LanguageSupportService) { }

  setUser(user: UserInfoResponse | null) {
    this._user.set(user);

    if (user?.preferredLanguage) {
      const langString = this.languageService.convertEnumToString(user?.preferredLanguage);
      this.languageService.currentLanguage = langString;
    }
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
}

