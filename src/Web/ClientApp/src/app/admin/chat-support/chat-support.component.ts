import {AfterViewInit, Component, ElementRef, inject, OnInit, signal, ViewChild} from '@angular/core';
import {MatFormField, MatPrefix, MatSuffix} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {MatMiniFabButton} from "@angular/material/button";
import {DatePipe} from "@angular/common";
import {MatListOption, MatSelectionList} from "@angular/material/list";
import {ActivatedRoute, Router, RouterOutlet} from "@angular/router";
import {
  ConversationResponse,
  ConversationsClient,
  PaginatedListOfChatMessageResponse,
  SendMessageCommand
} from "../../web-api-client";
import {catchError, finalize, map, tap} from "rxjs/operators";
import {EMPTY, Subject, takeUntil} from "rxjs";
import {LanguageSupportService} from "../../core/services/language-support.service";
import {FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslateService} from "@ngx-translate/core";
import {SnackbarService} from "../../core/services/snackbar.service";
import {LoaderComponent} from "../../shared/loader/loader.component";

@Component({
  selector: 'app-chat-support',
  standalone: true,
  imports: [
    MatFormField,
    MatIcon,
    MatInput,
    MatMiniFabButton,
    MatPrefix,
    MatSuffix,
    DatePipe,
    MatSelectionList,
    MatListOption,
    RouterOutlet,
    ReactiveFormsModule,
    FormsModule,
    LoaderComponent
  ],
  templateUrl: './chat-support.component.html',
  styleUrl: './chat-support.component.css'
})
export class ChatSupportComponent implements OnInit, AfterViewInit {

  activeLink: string | null = null;
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  #conversationsService = inject(ConversationsClient);
  #language = inject(LanguageSupportService);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);

  pageNumber = 1;
  pageSize = 10;

  @ViewChild('chatBody') chatBody!: ElementRef;
  @ViewChild('conversationsList') conversationsList!: MatSelectionList;

  readonly loading = signal<boolean>(true);
  readonly error = signal<boolean>(false);

  messages = signal<PaginatedListOfChatMessageResponse | null>(null);
  conversations = signal<ConversationResponse[] | null>(null);
  selected: ConversationResponse;

  formGroup: FormGroup;
  #fb = inject(FormBuilder);
  private _onDestroy = new Subject<void>();

  ngOnInit() {
    this.buildForm();
    this.getConversations();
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

  /*  addMessage(msg: ChatMessage) {
      this.messages.push(msg);

      setTimeout(() => {
        this.keepScrollAtBottom();
      });
    }*/


  get hasSelection(): boolean {
    return !!this.conversationsList?.selectedOptions.selected.length;
  }

  getConversations() {
    this.#conversationsService.conversations_GetPaginated(this.#language.currentLanguageEnum, this.pageNumber, this.pageSize)
      .pipe(
        map((response: any) => response.items),
        tap(items => {
          this.conversations.set(items);
        }),
        finalize(() => this.loading.set(false)),
        catchError(_ => {
          this.error.set(true);
          return EMPTY;
        })
      ).subscribe();
  }

  getMessages(conversationId: string) {
    this.#router.navigate([conversationId], {relativeTo: this.#activatedRoute})
  }

  loadMoreMessages(conversationId: string) {
    this.pageNumber++;
    this.getMessages(conversationId);
  }

  sendMessage() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }
    //const cmd = new SendMessageCommand();
    let cmd = Object.assign(this.formGroup.value, new SendMessageCommand());
    cmd.conversationId = this.selected[0].id;
    cmd.recipientId = this.selected[0].participant.userId;
    this.#conversationsService.conversations_SendMessage(cmd).pipe(
      takeUntil(this._onDestroy),
      tap(_ => {
        console.log('success')
      }),
      catchError(x => {
        if (!x.errors)
          this.#snackbar.error(x.message || this.#translate.instant('messages.sendingMessageFailed'));
        return EMPTY
      })
    ).subscribe();
  }

  getConversationWithUser(userId: string) {
    this.#conversationsService.conversations_GetConversationWithUser(userId, this.#language.currentLanguageEnum)
      .pipe(
        tap(response => {
          this.messages.set(response);
        }),
        finalize(() => this.loading.set(false)),
        catchError(_ => {
          this.error.set(true);
          return EMPTY;
        })
      ).subscribe();
  }
}
