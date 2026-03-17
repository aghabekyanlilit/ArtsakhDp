import { Component } from '@angular/core';
import { MatButton } from "@angular/material/button";
import { TranslatePipe } from "@ngx-translate/core";
import { MatIcon } from "@angular/material/icon";
import { RouterLink } from "@angular/router";

@Component({
  selector: 'app-chat-error',
  standalone: true,
  imports: [
    MatButton,
    MatIcon,
    TranslatePipe,
    RouterLink
  ],
  templateUrl: './chat-error.component.html',
  styleUrl: './chat-error.component.css'
})
export class ChatErrorComponent {

}
