import {inject, Injectable} from '@angular/core';
import {ActionHistoriesClient, EntityType, HistoryEventType} from "../../web-api-client";
import {LanguageSupportService} from "../../core/services/language-support.service";

export class GetActionHistoryQuery{
  entityType: EntityType;
  historyEventType: HistoryEventType;
  targetDisplayName: string;
  userFirstName: string;
  userLastName: string;
  userEmail: string;
  fromDate: string;
  toDate: string;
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
      query.entityType, query.historyEventType, query.targetDisplayName, query.userFirstName, query.userLastName,
      query.userEmail, query.fromDate, query.toDate, query.pageNumber, query.pageSize);
  }
}
