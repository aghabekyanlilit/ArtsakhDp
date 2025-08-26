import {Component, EventEmitter, Input, Output} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {MatButtonModule} from "@angular/material/button";

@Component({
  selector: 'app-empty-view',
  standalone: true,
  imports: [
    TranslatePipe, MatIcon, MatButtonModule
  ],
  templateUrl: './empty-view.component.html',
  styleUrl: './empty-view.component.css'
})
export class EmptyViewComponent {
  @Input() imageUrl: string = 'assets/images/no-data.svg';
  @Input() imageHeight: number = 150;

  @Input() text: string = 'noDataYet';
  @Input() withButton: boolean = true;
  @Input() buttonText!: string;
  @Input() buttonIcon: string = 'person_add';

  @Output() buttonClick = new EventEmitter<void>();
}
