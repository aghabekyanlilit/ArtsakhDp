import {AfterViewInit, Component, computed, ElementRef, inject, OnInit, signal, ViewChild} from '@angular/core';
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {MessageComponent} from "../shared/chat/message/message.component";
import {NgForOf, NgIf} from "@angular/common";
import {MatMiniFabButton} from "@angular/material/button";
import {MatDivider} from "@angular/material/divider";
import {catchError, finalize, map, tap} from "rxjs/operators";
import {EMPTY, Subject, takeUntil} from "rxjs";
import {
  ChatMessageResponse,
  ConversationsClient,
  PaginatedListOfChatMessageResponse,
  SendMessageCommand
} from "../web-api-client";
import {FormBuilder, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {SnackbarService} from "../core/services/snackbar.service";
import {TranslateService} from "@ngx-translate/core";
import {toSignal} from "@angular/core/rxjs-interop";
import {UsersClient} from "../auth-api-client";
import {LanguageSupportService} from "../core/services/language-support.service";
import {MatProgressSpinner} from "@angular/material/progress-spinner";
import {LoaderComponent} from "../shared/loader/loader.component";

@Component({
  selector: 'app-chat-support',
  standalone: true,
  imports: [
    MatFormFieldModule, MatInput, MatIcon, MessageComponent, NgForOf, MatMiniFabButton, MatDivider, ReactiveFormsModule, MatProgressSpinner, NgIf, LoaderComponent
  ],
  templateUrl: './chat-support.component.html',
  styleUrl: './chat-support.component.css'
})
export class ChatSupportComponent implements OnInit, AfterViewInit {

  #language = inject(LanguageSupportService);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #conversationsService = inject(ConversationsClient);
  #user = inject(UsersClient);

  messages = signal<ChatMessageResponse[] | []>([]);
  conversationId = signal<string | null>(null);

  pageNumber = 1;
  pageSize = 10;

  readonly loading = signal<boolean>(true);
  readonly error = signal<boolean>(false);

  @ViewChild('chatBody') chatBody!: ElementRef;

  formGroup: FormGroup;
  #fb = inject(FormBuilder);
  private _onDestroy = new Subject<void>();
  private user$ = computed(() =>
    this.#user.users_GetUserInfo(this.#language.currentLanguageEnum)
  );
  user = toSignal(this.user$(), {initialValue: null});
  ngOnInit() {
    this.getSupportConversationId();
    this.buildForm();
    this.getMessages();
  }

  ngAfterViewInit() {
    // wait one tick to be 100% safe
    setTimeout(() => {
      if (this.chatBody) {
        this.keepScrollAtBottom();
      }
    });
  }

  buildForm(): any {
    this.formGroup = this.#fb.group({
      body: ['', Validators.required]
    })
  }

  onInput(event: Event) {
    this.autoResize(event);
    this.keepScrollAtBottom();
  }

  keepScrollAtBottom() {
    const el = this.chatBody.nativeElement;
    el.scrollTop = el.scrollHeight;
  }

  autoResize(event: Event) {
    const textarea = event.target as HTMLTextAreaElement;
    textarea.style.height = 'auto';
    textarea.style.height = textarea.scrollHeight + 'px';
  }

  addMessage(msg: ChatMessageResponse) {
    /*    this.messages.push(msg);

        setTimeout(() => {
          this.keepScrollAtBottom();
        });*/
  }

  getSupportConversationId() {
    this.#conversationsService.conversations_GetSupportConversationId().pipe(
      takeUntil(this._onDestroy),
      tap(conversationId => this.conversationId.set(conversationId)),
      catchError(_ => {
        this.error.set(true);
        return EMPTY;
      })
    ).subscribe();
  }

  getMessages() {
    const pageNumber = 1;
    const pageSize = 10;
    this.#conversationsService.conversations_GetAllSupportMessages(pageNumber, pageSize)
      .pipe(
        map(response => response.items),
        tap(items => {
          this.messages.set(items.reverse());
          setTimeout(() => {
            this.keepScrollAtBottom();
          });
        }),
        finalize(() => this.loading.set(false)),
        catchError(_ => {
          this.error.set(true);
          return EMPTY;
        })
      ).subscribe();
  }

  sendMessage() {
    if (this.formGroup.invalid || !this.formGroup.value) {
      this.formGroup.markAllAsTouched();
      return;
    }
    let cmd = Object.assign(this.formGroup.value, new SendMessageCommand());
    cmd.conversationId = this.conversationId;
    cmd.recipientId = null;
    this.#conversationsService.conversations_SendMessage(cmd).pipe(
      takeUntil(this._onDestroy),
      tap(_ => {
        this.formGroup.reset();
      }),
      catchError(x => {
        if (!x.errors)
          this.#snackbar.error(x.message || this.#translate.instant('messages.sendingMessageFailed'));
        return EMPTY
      })
    ).subscribe();
  }

}
