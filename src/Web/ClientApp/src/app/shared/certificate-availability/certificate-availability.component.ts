import {Component, Input} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatIcon} from "@angular/material/icon";
import {NgClass} from "@angular/common";

@Component({
  selector: 'app-certificate-availability',
  standalone: true,
  imports: [
    TranslatePipe,
    MatIcon,
    NgClass
  ],
  templateUrl: './certificate-availability.component.html',
  styleUrl: './certificate-availability.component.css'
})
export class CertificateAvailabilityComponent {
  @Input() propertyStatus: boolean = false;
  @Input() label: string = 'hasCertificateFiles';

}
