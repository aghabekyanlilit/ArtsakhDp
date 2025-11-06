import {inject, Injectable} from '@angular/core';
import {ActionHistoriesClient, EntityType, HistoryEventType} from "../../web-api-client";
import {LanguageSupportService} from "../../core/services/language-support.service";

export class GetActionHistoryQuery{
  entityType: EntityType;
  historyEventType: HistoryEventType;
  pageNumber: number;
  pageSize: number;
}

@Injectable({
  providedIn: 'root'
})
export class ActionHistoryService {
  private actionHistories = inject(ActionHistoriesClient);
  private languageService = inject(LanguageSupportService);

  getActionHistories(query: GetActionHistoryQuery){
    return this.actionHistories.actionHistories_GetPaginated(this.languageService.currentLanguageEnum,
      query.entityType, query.historyEventType,
      null, null, null, null, null, null, query.pageNumber, query.pageSize);
  }
}
