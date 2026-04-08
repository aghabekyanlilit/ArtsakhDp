import { inject, Injectable } from '@angular/core';
import {
  BlockGroupChatCommand,
  ConversationParticipantsClient,
  ConversationsClient,
  Language,
  UnblockGroupChatCommand,
} from '../../web-api-client';
import { LanguageSupportService } from '../../core/services/language-support.service';

export class GetGroupsQuery {
  search: string;
  pageNumber: number;
  pageSize: number;
}

@Injectable({
  providedIn: 'root',
})
export class GroupsService {
  private conversationsClient = inject(ConversationsClient);
  private participantsClient = inject(ConversationParticipantsClient);
  private languageService = inject(LanguageSupportService);

  getGroups(query: GetGroupsQuery) {
    return this.conversationsClient.conversations_GetGroupsForEmployee(
      query.search,
      query.pageNumber,
      query.pageSize,
    );
  }

  blockGroup(id: string) {
    return this.conversationsClient.conversations_BlockGroup(
      new BlockGroupChatCommand({ conversationId: id }),
    );
  }

  unblockGroup(id: string) {
    return this.conversationsClient.conversations_UnblockGroup(
      new UnblockGroupChatCommand({ conversationId: id }),
    );
  }

  getGroupParticipants(id: string, pageNumber: number = 1, pageSize: number = 100) {
    return this.participantsClient.conversationParticipants_GetGroupParticipants(
      id,
      this.languageService.currentLanguageEnum,
      pageNumber,
      pageSize,
    );
  }
}
