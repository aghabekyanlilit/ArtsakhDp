import {Component, input} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";

@Component({
  selector: 'app-co-owner',
  standalone: true,
    imports: [
        TranslatePipe
    ],
  templateUrl: './co-owner.component.html',
  styleUrl: './co-owner.component.css'
})
export class CoOwnerComponent {
  readonly coOwner = input<any | null>(null);
  readonly isLegal = input<boolean | null>(null);

}
