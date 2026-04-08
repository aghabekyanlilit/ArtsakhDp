import {
  AfterViewChecked,
  Component,
  ElementRef,
  EventEmitter,
  Input,
  Output,
  signal,
  ViewChild,
  inject,
  OnChanges,
  SimpleChanges,
} from '@angular/core';
import { LanguageSupportService } from '../../../core/services/language-support.service';
import { CommonModule } from '@angular/common';
import { MatIconModule } from '@angular/material/icon';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TranslateModule } from '@ngx-translate/core';
import { MessageComponent } from '../message/message.component';
import { LoaderComponent } from '../../loader/loader.component';
import { ChatMessageResponse } from '../../../web-api-client';
import { MatCard } from '@angular/material/card';
import { MatDivider } from '@angular/material/divider';

@Component({
  selector: 'app-chat-window',
  standalone: true,
  imports: [
    CommonModule,
    MatIconModule,
    FormsModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatInputModule,
    MatMenuModule,
    MatProgressSpinnerModule,
    TranslateModule,
    MessageComponent,
    LoaderComponent,
    MatCard,
    MatDivider,
  ],
  templateUrl: './chat-window.component.html',
  styleUrl: './chat-window.component.scss',
})
export class ChatWindowComponent implements AfterViewChecked, OnChanges {
  @Input() messages: any[] = [];
  @Input() currentUserId: string | null | undefined = null;
  @Input() chatTitle: string = '';
  @Input() chatSubtitle: string = '';
  @Input() chatTitleI18nKey: string = '';
  @Input() chatAvatarUrl: string | null | undefined = null;
  @Input() isGroupChat: boolean = false;
  @Input() isBlockedByMe: boolean = false;
  @Input() isLeft: boolean = false;
  @Input() isBlocked: boolean = false;

  @Input() loading: boolean = false;
  @Input() hasNextPage: boolean = false;
  @Input() isSubmitting: boolean = false;
  @Input() draftKey: string | null = null;

  // Option to show/hide emoji picker
  @Input() showEmojiPicker: boolean = true;

  @Output() sendMessageEvent = new EventEmitter<string>();
  @Output() loadMoreEvent = new EventEmitter<number>();
  @Output() deleteGroupEvent = new EventEmitter<void>();

  @ViewChild('chatBody') private chatBody!: ElementRef;
  @ViewChild('messageInput') private messageInput!: ElementRef<HTMLTextAreaElement>;

  #language = inject(LanguageSupportService);

  newMessage = signal<string>('');
  private drafts = new Map<string, string>();

  // Managing scrolling history
  private startingScrollHeight = 0;
  private isInitialLoad = true;

  // Managing emoji menu hover state
  private menuHoverTimeout: any;

  emojis = [
    '😀',
    '😃',
    '😄',
    '😁',
    '😆',
    '😅',
    '😂',
    '🤣',
    '😭',
    '😉',
    '😗',
    '😙',
    '😚',
    '😘',
    '🥰',
    '😍',
    '🤩',
    '🥳',
    '🫠',
    '🙃',
    '🫠',
    '🤐',
    '🤨',
    '😐',
    '😑',
    '😶',
    '😏',
    '😒',
    '🙄',
    '😬',
    '😮‍💨',
    '🤥',
    '😌',
    '😔',
    '😪',
    '🤤',
    '😴',
    '😷',
    '🤒',
    '🤕',
    '🤢',
    '🤮',
    '🤧',
    '🥵',
    '🥶',
    '🥴',
    '😵',
    '😵‍💫',
    '🤯',
    '🤠',
    '🥳',
    '😎',
    '🤓',
    '🧐',
    '😕',
    '😟',
    '🙁',
    '☹️',
    '😮',
    '😯',
    '😲',
    '😳',
    '🥺',
    '🥹',
    '😦',
    '😧',
    '😨',
    '😰',
    '😥',
    '😢',
    '😱',
    '😖',
    '😣',
    '😞',
    '😓',
    '😩',
    '😫',
    '🥱',
    '😤',
    '😡',
    '😠',
    '🤬',
    '😈',
    '👿',
    '💀',
    '👻',
    '👽',
    '👾',
    '🤖',
    '💩',
    '👋',
    '🤚',
    '🖐️',
    '✋',
    '🖖',
    '👌',
    '🤌',
    '🤏',
    '✌️',
    '🤞',
    '🤟',
    '🤘',
    '🤙',
    '👈',
    '👉',
    '👆',
    '🖕',
    '👇',
    '☝️',
    '👍',
    '👎',
    '✊',
    '👊',
    '🤛',
    '🤜',
    '👏',
    '🙌',
    '👐',
    '🤲',
    '🤝',
    '🙏',
    '✍️',
    '💅',
    '🤳',
    '💪',
    '🦾',
    '🦵',
    '🦿',
    '🦶',
    '👣',
    '❤️',
    '🧡',
    '💛',
    '💚',
    '💙',
    '💜',
    '🤎',
    '🖤',
    '🤍',
    '💔',
    '❤️‍🔥',
    '❤️‍🩹',
    '❣️',
    '💕',
    '💞',
    '💓',
    '💗',
    '💖',
    '💘',
    '💝',
  ];

  ngOnChanges(changes: SimpleChanges) {
    if (changes['draftKey']) {
      const prevKey = changes['draftKey'].previousValue;
      const currentKey = changes['draftKey'].currentValue;

      // Save previous draft
      if (prevKey) {
        this.drafts.set(prevKey, this.newMessage());
      }

      // Restore current draft
      if (currentKey) {
        this.newMessage.set(this.drafts.get(currentKey) || '');
      } else {
        this.newMessage.set('');
      }
    }

    if (
      (changes['loading'] && !changes['loading'].currentValue) ||
      changes['chatTitle'] ||
      changes['chatTitleI18nKey']
    ) {
      this.focusInput();
    }
  }

  private focusInput() {
    setTimeout(() => {
      if (this.messageInput?.nativeElement) {
        this.messageInput.nativeElement.focus();
      }
    });
  }

  ngAfterViewChecked() {
    if (this.isInitialLoad && this.messages.length > 0) {
      this.scrollToBottom();
      this.isInitialLoad = false;
    }
  }

  scrollToBottom(): void {
    if (this.chatBody?.nativeElement) {
      try {
        this.chatBody.nativeElement.scrollTop = this.chatBody.nativeElement.scrollHeight;
      } catch (err) {}
    }
  }

  onScroll(event: any) {
    // Check if the user has scrolled to the top
    if (event.target.scrollTop === 0 && !this.loading && this.hasNextPage) {
      this.startingScrollHeight = event.target.scrollHeight;
      this.loadMoreEvent.emit(this.startingScrollHeight);
    }
  }

  // Called from parent after new messages are loaded (prefixed)
  public restoreScrollPosition(previousScrollHeight: number) {
    setTimeout(() => {
      if (this.chatBody?.nativeElement) {
        const newScrollHeight = this.chatBody.nativeElement.scrollHeight;
        this.chatBody.nativeElement.scrollTo(0, newScrollHeight - previousScrollHeight);
      }
    });
  }

  // Emoji Menu Hover Handlers
  onEmojiTriggerEnter(trigger: any) {
    if (this.menuHoverTimeout) {
      clearTimeout(this.menuHoverTimeout);
    }
    trigger.openMenu();
  }

  onEmojiMenuLeave(trigger: any) {
    this.menuHoverTimeout = setTimeout(() => {
      trigger.closeMenu();
    }, 150);
  }

  onEmojiContainerEnter() {
    if (this.menuHoverTimeout) {
      clearTimeout(this.menuHoverTimeout);
    }
  }

  addEmoji(emoji: string) {
    this.newMessage.update((current) => current + emoji);
    setTimeout(() => this.adjustInputHeight());
  }

  adjustInputHeight() {
    if (this.messageInput?.nativeElement) {
      this.messageInput.nativeElement.style.height = 'auto';
      this.messageInput.nativeElement.style.height = this.messageInput.nativeElement.scrollHeight + 'px';
    }
  }

  autoResize(event: Event) {
    this.adjustInputHeight();
  }

  onInput(event: Event) {
    this.autoResize(event);
    this.scrollToBottom();
  }

  sendMessage() {
    const text = this.newMessage().trim();
    if (!text || this.isSubmitting || this.isBlockedByMe || this.isLeft || this.isBlocked) return;

    this.sendMessageEvent.emit(text);
    this.newMessage.set('');
    setTimeout(() => this.adjustInputHeight());
    if (this.draftKey) {
      this.drafts.delete(this.draftKey);
    }

    // Auto scroll happens via ngAfterViewChecked, but can also be forced here if needed
    // setTimeout(() => this.scrollToBottom(), 50);
  }

  isDifferentDay(date1: Date | string | undefined, date2: Date | string | undefined): boolean {
    if (!date1) return true;
    if (!date2) return true;
    const d1 = new Date(date1);
    const d2 = new Date(date2);
    return (
      d1.getFullYear() !== d2.getFullYear() ||
      d1.getMonth() !== d2.getMonth() ||
      d1.getDate() !== d2.getDate()
    );
  }

  getDividerTitle(date: Date | string): string {
    const d = new Date(date);

    return new Intl.DateTimeFormat(this.#language.localeMappingValue, {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
    }).format(d);
  }
}
