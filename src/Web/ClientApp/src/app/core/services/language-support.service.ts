import { Injectable, Injector } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { registerLocaleData } from '@angular/common';
import localeHy from '@angular/common/locales/hy';
import localeEn from '@angular/common/locales/en';
import localeRu from '@angular/common/locales/ru';
import { DatePipe } from '@angular/common';
import { Language } from '../../web-api-client';
import { DateAdapter } from '@angular/material/core';
import 'moment/locale/hy-am';
import 'moment/locale/ru';

export interface DisplayLanguage {
  key: string;
  value: string;
}

@Injectable({ providedIn: 'root' })
export class LanguageSupportService {
  // Supported languages
  languages = ['hy', 'en', 'ru'];

  languagesToDisplay: DisplayLanguage[] = [
    { key: 'hy', value: 'Հայերեն' },
    { key: 'en', value: 'English' },
    { key: 'ru', value: 'Русский' },
  ];

  // Mapping to Angular-compatible locale strings
  private localeMapping: Record<string, string> = {
    hy: 'hy-am',
    en: 'en',
    ru: 'ru',
  };

  constructor(
    private translateService: TranslateService,
    private injector: Injector
  ) {
    // Synchronize DateAdapter locale on language change
    this.translateService.onLangChange.subscribe((event) => {
      try {
        const dateAdapter = this.injector.get(DateAdapter);
        dateAdapter.setLocale(this.localeMapping[event.lang] || 'ru-RU');
      } catch (e) {
        // Handle cases where DateAdapter might not be provided yet
      }
    });

    // Register all locales synchronously
    registerLocaleData(localeHy, 'hy-AM');
    registerLocaleData(localeEn, 'en-US');
    registerLocaleData(localeRu, 'ru-RU');
  }

  /** Initialize language from localStorage or default */
  initLanguage() {
    const language = localStorage.getItem('selectedLanguage') || 'ru';
    this.setCurrentLanguage(language);
    this.translateService.setDefaultLang('ru');
  }

  /** Dynamically set the current language */
  set currentLanguage(language: string) {
    this.setCurrentLanguage(language);
  }

  /** Get the current language key */
  get currentLanguage(): string {
    return (
      this.translateService.currentLang ||
      localStorage.getItem('selectedLanguage') ||
      this.translateService.defaultLang
    );
  }

  /** Get current language enum */
  get currentLanguageEnum(): Language {
    return this.convertLangStrToEnum(this.currentLanguage);
  }

  /** Get the Angular locale string for MAT_DATE_LOCALE, DatePipe, etc. */
  get localeMappingValue(): string {
    return this.localeMapping[this.currentLanguage] || 'en-US';
  }

  /** Translate a key with optional value */
  getTranslationWithKeyAndValue(key: string, value: string): string {
    return this.translateService.instant(`${key}.${value}`);
  }

  /** Translate a single message key with optional parameters */
  getTranslation(message: string, params?: any) {
    return this.translateService.instant(message, params);
  }

  /** Convert language string to enum */
  convertLangStrToEnum(lang: string): Language {
    return this.langStrToEnumMapping[lang] || Language.En;
  }

  /** Check if a language is supported */
  isValidLanguage(lang: string): boolean {
    return this.languages.includes(lang);
  }

  /** Internal helper to set language consistently */
  private setCurrentLanguage(language: string) {
    if (!this.isValidLanguage(language)) {
      language = 'ru';
    }

    localStorage.setItem('selectedLanguage', language);
    this.translateService.use(language);
    this.translateService.currentLang = language;
  }

  /** Mapping from string to Language enum */
  private langStrToEnumMapping: Record<string, Language> = {
    hy: Language.Hy,
    en: Language.En,
    ru: Language.Ru,
  };

  /** Mapping from Language enum to string */
  private langEnumToStringMap: Record<Language, string> = {
    [Language.Hy]: 'hy',
    [Language.En]: 'en',
    [Language.Ru]: 'ru',
  };

  /** Convert enum to string key */
  convertEnumToString(lang: Language): string {
    return this.langEnumToStringMap[lang] || 'ru';
  }
}
