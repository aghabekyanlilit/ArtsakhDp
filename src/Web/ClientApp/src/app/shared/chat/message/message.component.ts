import { Component, Input } from '@angular/core';
import { DatePipe, NgIf } from "@angular/common";
import { MatIcon } from "@angular/material/icon";
import { ChatMessageResponse } from "../../../web-api-client";
import { TranslatePipe } from "@ngx-translate/core";
import { ChatSystemMessagePipe } from "../pipes/chat-system-message.pipe";

@Component({
  selector: 'app-message',
  standalone: true,
  imports: [
    DatePipe, MatIcon, NgIf, TranslatePipe, ChatSystemMessagePipe
  ],
  templateUrl: './message.component.html',
  styleUrl: './message.component.css'
})
export class MessageComponent {
  @Input() message: ChatMessageResponse = null;
  @Input() currentUserId: string = null;
  @Input() isAdmin: boolean = false;
  @Input() isGroupChat: boolean = false;
}
