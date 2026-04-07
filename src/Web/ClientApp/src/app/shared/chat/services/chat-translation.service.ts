import { Injectable } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { map, Observable, of } from 'rxjs';

export interface SystemMessageData {
    key: string;
    params: { [key: string]: any };
}

@Injectable({
    providedIn: 'root'
})
export class ChatTranslationService {
    constructor(private translate: TranslateService) { }

    parseSystemMessage(body: string): SystemMessageData {
        if (!body) return { key: '', params: {} };

        try {
            if (body.trim().startsWith('{')) {
                const data = JSON.parse(body);
                if (data && typeof data === 'object') {
                    const key = data.Key || data.key;
                    const params = data.Params || data.params || data.params_ || data.parameters;

                    if (key) {
                        const normalizedParams: { [key: string]: any } = {};
                        if (params && typeof params === 'object') {
                            Object.keys(params).forEach(pKey => {
                                let value = params[pKey];

                                // Check if there's a localized version available
                                const translationsKey = pKey.endsWith('Name') ? pKey + 'Translations' : null;
                                if (translationsKey && params[translationsKey]) {
                                    value = this.getTranslatedName(params[translationsKey], value);
                                }

                                normalizedParams[pKey] = value;
                                normalizedParams[pKey.toLowerCase()] = value;

                                if (pKey.includes('Name')) {
                                    normalizedParams[pKey.replace('Name', 'name')] = value;
                                }
                            });
                        }

                        return {
                            key: key,
                            params: normalizedParams
                        };
                    }
                }
            }
        } catch (e) {
            // Not a JSON or invalid format
        }

        return {
            key: body,
            params: {}
        };
    }

    getTranslatedName(translations: any[] | undefined, defaultName: string): string {
        if (!translations || translations.length === 0) return defaultName;

        const currentLang = this.translate.currentLang || 'hy';
        const targetLang = currentLang.toLowerCase();

        const getLangString = (lang: any): string => {
            if (lang === 1) return 'hy';
            if (lang === 2) return 'ru';
            if (lang === 3) return 'en';
            if (typeof lang === 'string') return lang.toLowerCase();
            return '';
        };

        const translation = translations.find(t => getLangString(t.language) === targetLang)
            || translations.find(t => getLangString(t.language) === 'hy')
            || translations.find(t => getLangString(t.language) === 'en')
            || translations[0];

        if (translation) {
            return `${translation.firstName || ''} ${translation.lastName || ''}`.trim() || defaultName;
        }

        return defaultName;
    }

    getTranslation(body: string): Observable<string> {
        const data = this.parseSystemMessage(body);
        if (!data.key) return of(body);

        return this.translate.get('supportChat.' + data.key, data.params).pipe(
            map(translated => this.manualInterpolate(translated, data.params))
        );
    }

    getTranslationSync(body: string): string {
        const data = this.parseSystemMessage(body);
        if (!data.key) return body;

        const translated = this.translate.instant('supportChat.' + data.key, data.params);
        return this.manualInterpolate(translated, data.params);
    }

    private manualInterpolate(translated: string, params: any): string {
        if (!translated || !params || typeof params !== 'object') return translated;

        let result = translated;
        if (result.includes('{{')) {
            Object.keys(params).forEach(key => {
                const value = params[key];
                if (value !== undefined && value !== null) {
                    // Replace {{senderName}}, {{ senderName }}, etc.
                    const escapedKey = key.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
                    const regex = new RegExp(`{{\\s*${escapedKey}\\s*}}`, 'gi');
                    result = result.replace(regex, value);

                    // Also handle common variations if regex didn't catch weird cases
                    const patterns = [`{{${key}}}`, `{{ ${key} }}`, `{{ ${key}}}`, `{{${key} }}`];
                    patterns.forEach(pattern => {
                        result = result.split(pattern).join(value);
                    });
                }
            });
        }
        return result;
    }
}
