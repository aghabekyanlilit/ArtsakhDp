import {Component, EventEmitter, Input, Output} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {MatButtonModule} from "@angular/material/button";
import {MatTooltipModule} from "@angular/material/tooltip";

@Component({
  selector: 'app-empty-view',
  standalone: true,
  imports: [
    TranslatePipe, MatIcon, MatButtonModule, MatTooltipModule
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
  @Input() isDisabled: boolean = false;
  @Input() tooltipText: string = '';

  @Output() buttonClick = new EventEmitter<void>();
}
