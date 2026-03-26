import { Component, Input, inject } from '@angular/core';
import { Clipboard } from '@angular/cdk/clipboard';
import { MatIcon } from '@angular/material/icon';
import { MatIconButton } from '@angular/material/button';
import { SnackbarService } from '../../core/services/snackbar.service';
import { TranslateService } from '@ngx-translate/core';
import { MatTooltip } from '@angular/material/tooltip';

@Component({
  selector: 'app-copy-content',
  standalone: true,
  imports: [MatIcon, MatIconButton, MatTooltip],
  templateUrl: './copy-content.component.html',
  styleUrl: './copy-content.component.css',
})
export class CopyContentComponent {
  #clipboard = inject(Clipboard);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);

  @Input() value: string = '';

  copy(): void {
    this.#clipboard.copy(this.value);
    let msg = this.#translate.instant('copied');
    this.#snackbar.success(msg);
  }
}
