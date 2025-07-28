import {Component, input, OnInit, output} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatIconButton} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {CoOwnerSearchResponse} from "../../web-api-client";

@Component({
  selector: 'app-co-owner',
  standalone: true,
  imports: [
    TranslatePipe,
    MatIconButton,
    MatIcon
  ],
  templateUrl: './co-owner.component.html',
  styleUrl: './co-owner.component.css'
})
export class CoOwnerComponent implements OnInit{
  readonly coOwner = input<CoOwnerSearchResponse | null>(null);
  readonly isLegal = input<boolean | null>(null);
  readonly deleted = output<string>();

  ngOnInit() {
    console.log('wwwwwwwwwww', this.coOwner(), this.coOwner().fullName)
  }

  emitDelete(){
    this.deleted.emit(this.coOwner().id);
  }
}
