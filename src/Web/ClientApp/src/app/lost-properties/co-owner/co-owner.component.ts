import {Component, input, model, OnInit, output} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatIconButton} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {OwnerResponse} from '../../web-api-client';
import {NgIf} from "@angular/common";
import {FormsModule, ReactiveFormsModule} from "@angular/forms";
import {MatFormField, MatLabel} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";

@Component({
  selector: 'app-co-owner',
  standalone: true,
  imports: [
    TranslatePipe,
    MatIconButton,
    MatIcon,
    NgIf,
    FormsModule,
    MatFormField,
    MatInput,
    MatLabel,
    ReactiveFormsModule
  ],
  templateUrl: './co-owner.component.html',
  styleUrl: './co-owner.component.css'
})
export class CoOwnerComponent{
  readonly coOwner = model<OwnerResponse | null>(null);
  readonly isLegal = input<boolean>(false);
  readonly isEditable = input<boolean>(true);
  readonly isDeletable = input<boolean>(true);
  deleted = output<string>();
  percentageChanged = output();

  emitDelete(){
    this.deleted.emit(this.coOwner().id);
  }

  percentageChange(){
    this.percentageChanged.emit();
  }
}
