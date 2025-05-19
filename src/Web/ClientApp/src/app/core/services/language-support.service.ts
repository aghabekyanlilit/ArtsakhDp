import { registerLocaleData } from '@angular/common';
import { inject, Injectable } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';

export interface DisplayLanguage {
  key: string;
  value: string;
}

@Injectable({ providedIn: 'root' })
export class LanguageSupportService {

  languages = ['am', 'en', 'ru'];

  languagesToDisplay: DisplayLanguage[] = [
    { key: 'am', value: 'Հայերեն' },
    { key: 'en', value: 'English' },
    { key: 'ru', value: 'Русский' },
  ];

  private localeMapping: Record<string, string> = {
    am: 'am-AM',
    en: 'en-US',
    ru: 'ru-RU',
  };

  constructor(private translateService: TranslateService) {
    this.initLanguage();
    this.registerLocaleData(this.currentLanguage);
  }

  initLanguage() {
    // Check if a language is stored in local storage
    const language =
      localStorage.getItem('selectedLanguage') ?? 'ru';
    localStorage.setItem('selectedLanguage', language!);
    this.translateService.use(language!);
    this.translateService.currentLang = language!;
    this.translateService.setDefaultLang('ru');
  }

  set currentLanguage(language: string) {
    this.translateService.use(language);
    localStorage.setItem('selectedLanguage', language);
    this.translateService.currentLang = language;
    this.registerLocaleData(language);
  }

  get localeMappingValue() {
    return this.localeMapping[this.currentLanguage];
  }

  get currentLanguage() {
    return (
      this.translateService.currentLang ?? localStorage.getItem('selectedLanguage') ?? this.translateService.defaultLang
    );
  }

  get currentLanguageEnum() {
    const lang =
      this.translateService.currentLang ??
      localStorage.getItem('selectedLanguage') ??
      this.translateService.defaultLang;

    return this.convertLangStrToEnum(lang);
  }

  getTranslationWithKeyAndValue(key: string, value: string): string {
    return this.translateService.instant(`${key}.${value}`);
  }

  getTranslation(message: string) {
    return this.translateService.instant(message);
  }

  private convertLangStrToEnum(lang: string) {
    return this.langStrToEnumMapping[lang] || LanguageType.English;
  }

  langStrToEnumMapping: Record<string, LanguageType> = {
    ['am']: LanguageType.Armenian,
    ['en']: LanguageType.English,
    ['ru']: LanguageType.Russian,
  };

  isValidLanguage(lang: string): boolean {
    return this.languages.includes(lang);
  }

  registerLocaleData(data: string) {
    const localeMap: Record<string, () => Promise<any>> = {
      am: () => import('@angular/common/locales/am'),
      en: () => import('@angular/common/locales/en'),
      ru: () => import('@angular/common/locales/ru'),
    };

    const loadLocale = localeMap[data] || localeMap['ru'];
    loadLocale().then(locale => {
      registerLocaleData(locale.default);
    });
  }
}

export enum LanguageType {
  Armenian,
  English,
  Russian,
}
