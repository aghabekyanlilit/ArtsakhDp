import { Component } from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {TranslatePipe} from "@ngx-translate/core";

@Component({
  selector: 'app-empty-chat',
  standalone: true,
  imports: [MatIcon, TranslatePipe],
  templateUrl: './empty-chat.component.html',
  styleUrl: './empty-chat.component.css'
})
export class EmptyChatComponent {

}
