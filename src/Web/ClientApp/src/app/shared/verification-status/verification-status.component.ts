import {Component, input} from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {TranslatePipe} from "@ngx-translate/core";
import {VerificationStatus} from "../../web-api-client";

@Component({
  selector: 'app-verification-status',
  standalone: true,
    imports: [
        MatIcon,
        TranslatePipe
    ],
  templateUrl: './verification-status.component.html',
  styleUrl: './verification-status.component.css'
})
export class VerificationStatusComponent {
  readonly propertyName = input<string | null>('people');
  readonly status = input<VerificationStatus | null>(null);
  protected readonly VerificationStatus = VerificationStatus;
}
