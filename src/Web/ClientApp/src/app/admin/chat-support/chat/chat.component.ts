import {Component, inject, Input, OnInit, signal} from '@angular/core';
import {ActivatedRoute} from "@angular/router";
import {MatIcon} from "@angular/material/icon";
import {MessageComponent} from "../../../shared/chat/message/message.component";
import {MatDivider} from "@angular/material/divider";
import {catchError, finalize, map, tap} from "rxjs/operators";
import {EMPTY} from "rxjs";
import {ChatMessageResponse, ConversationsClient, LegalPersonResponse} from "../../../web-api-client";
import {LanguageSupportService} from "../../../core/services/language-support.service";
import {MatFormFieldModule} from "@angular/material/form-field";

@Component({
  selector: 'app-chat',
  standalone: true,
  imports: [MatIcon, MessageComponent, MatDivider, MatFormFieldModule],
  templateUrl: './chat.component.html',
  styleUrl: './chat.component.css'
})
export class ChatComponent implements OnInit {
  #route = inject(ActivatedRoute);
  @Input() conversation!: LegalPersonResponse;

  ngOnInit() {
    this.#route.paramMap.subscribe(params => {
      const chatId = params.get('id');
      if (chatId) {
        this.getMessages(chatId);
      }
    });
  }

  #conversationsService = inject(ConversationsClient);
  messages = signal<ChatMessageResponse[] | []>([]);

  readonly loading = signal<boolean>(false);
  readonly error = signal<boolean>(false);
  #language = inject(LanguageSupportService);

  getMessages(conversationId: string) {
    const pageNumber = 1;
    const pageSize = 10;
    this.#conversationsService.conversations_GetMessages(conversationId, this.#language.currentLanguageEnum, pageNumber, pageSize)
      .pipe(
        map((response: any) => response.items),
        tap(items => {
          this.messages.set(items);
        }),
        finalize(() => this.loading.set(false)),
        catchError(_ => {
          this.error.set(true);
          return EMPTY;
        })
      ).subscribe();
  }

}
