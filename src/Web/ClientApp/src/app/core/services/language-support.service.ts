import { registerLocaleData } from '@angular/common';
import { inject, Injectable } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { Language } from '../../web-api-client';

export interface DisplayLanguage {
  key: string;
  value: string;
}

@Injectable({ providedIn: 'root' })
export class LanguageSupportService {
  en(language: string) {
      throw new Error('Method not implemented.');
  }

  languages = ['hy', 'en', 'ru'];

  languagesToDisplay: DisplayLanguage[] = [
    { key: 'hy', value: 'Հայերեն' },
    { key: 'en', value: 'English' },
    { key: 'ru', value: 'Русский' },
  ];

  private localeMapping: Record<string, string> = {
    hy: 'am-AM',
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
    return this.langStrToEnumMapping[lang] || Language.En;
  }

  langStrToEnumMapping: Record<string, Language> = {
    ['hy']: Language.Hy,
    ['en']: Language.En,
    ['ru']: Language.Ru,
  };

  isValidLanguage(lang: string): boolean {
    return this.languages.includes(lang);
  }

  registerLocaleData(data: string) {
    const localeMap: Record<string, () => Promise<any>> = {
      hy: () => import('@angular/common/locales/am'),
      en: () => import('@angular/common/locales/en'),
      ru: () => import('@angular/common/locales/ru'),
    };

    const loadLocale = localeMap[data] || localeMap['ru'];
    loadLocale().then(locale => {
      registerLocaleData(locale.default);
    });
  }

  private langEnumToStringMap: Record<Language, string> = {
    [Language.Hy]: 'hy',
    [Language.En]: 'en',
    [Language.Ru]: 'ru'
  };

  convertEnumToString(lang: Language): string {
    return this.langEnumToStringMap[lang] ?? 'ru';
  }
}
