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
                                // Add both original and lowercase version for maximum compatibility
                                normalizedParams[pKey] = params[pKey];
                                normalizedParams[pKey.toLowerCase()] = params[pKey];
                                // Also handle common camelCase to lowercase mismatch e.g. senderName -> sendername
                                if (pKey.includes('Name')) {
                                    normalizedParams[pKey.replace('Name', 'name')] = params[pKey];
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
                    // Replace {{key}}, {{ key }}, {{Key}}, {{ key}}
                    const patterns = [
                        `{{${key}}}`,
                        `{{ ${key} }}`,
                        `{{ ${key}}}`,
                        `{{${key} }}`
                    ];
                    patterns.forEach(pattern => {
                        result = result.split(pattern).join(value);
                    });

                    // Also try lowercase if the key has mixed case
                    if (key.toLowerCase() !== key) {
                        const lowerKey = key.toLowerCase();
                        const lowerPatterns = [
                            `{{${lowerKey}}}`,
                            `{{ ${lowerKey} }}`,
                            `{{ ${lowerKey}}}`,
                            `{{${lowerKey} }}`
                        ];
                        lowerPatterns.forEach(pattern => {
                            result = result.split(pattern).join(value);
                        });
                    }
                }
            });
        }
        return result;
    }
}
