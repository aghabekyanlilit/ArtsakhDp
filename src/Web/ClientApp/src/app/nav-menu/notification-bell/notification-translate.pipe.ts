import { Pipe, PipeTransform } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';

/**
 * Parses a notification title or body that may be stored as a JSON i18n payload:
 *   {"Key":"nots.verificationApprovedTitle"}
 *   {"Key":"nots.verificationRejectedBody","Params":{"reason":"..."}}
 *
 * Falls back to returning the raw value if it is not valid JSON or has no Key.
 * Pure: false so it re-runs whenever the active language changes.
 */
@Pipe({
  name: 'notificationTranslate',
  standalone: true,
  pure: false,
})
export class NotificationTranslatePipe implements PipeTransform {
  constructor(private translate: TranslateService) {}

  transform(value: string | null | undefined, additionalParams?: Record<string, any>): string {
    if (!value) return '';

    let key = value.trim();
    let params: Record<string, any> = additionalParams || {};

    // For backwards compatibility with old notifications stored as JSON string
    if (key.startsWith('{')) {
      try {
        const data = JSON.parse(key);
        key = data.Key ?? data.key ?? key;
        params = { ...params, ...(data.Params ?? data.params ?? {}) };
      } catch {
        // Not valid JSON – fall through and treat as regular string/key
      }
    }

    if (key) {
      let finalKey = key;

      // If the "reason" parameter is missing or empty, try the NoReason variant (e.g. verificationRejectedBody -> verificationRejectedBodyNoReason)
      const reason = params['reason'] ?? params['Reason'];
      if (!reason || reason === 'null') {
        const noReasonKey = key + 'NoReason';
        const translatedNoReason = this.translate.instant(noReasonKey);
        if (translatedNoReason !== noReasonKey) {
          finalKey = noReasonKey;
        }
      }

      const translated = this.translate.instant(finalKey, params);
      // translate.instant returns the key itself if not found – surface that as-is
      return translated;
    }

    return value;
  }
}
