import {Component, computed, inject} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatCardModule} from "@angular/material/card";
import {MatButton, MatIconButton} from "@angular/material/button";
import {MatListModule} from "@angular/material/list";
import {MatIcon} from "@angular/material/icon";
import {MatDialog} from "@angular/material/dialog";
import {ChangePasswordDialogComponent} from "./change-password-dialog/change-password-dialog.component";
import {ChangeContactInfoDialogComponent} from "./change-contact-info-dialog/change-contact-info-dialog.component";
import {Language, UsersClient} from "../auth-api-client";
import {toSignal} from "@angular/core/rxjs-interop";
import { LanguageSupportService } from '../core/services/language-support.service';

@Component({
  selector: 'app-account',
  standalone: true,
  imports: [
    TranslatePipe,
    MatCardModule,
    MatButton,
    MatListModule,
    MatIcon,
    MatIconButton
  ],
  templateUrl: './account.component.html',
  styleUrl: './account.component.css'
})
export class AccountComponent {

  #dialog = inject(MatDialog);
  #user = inject(UsersClient);
  #languageService = inject(LanguageSupportService);

  private user$ = computed(() =>
    this.#user.users_GetUserInfo(this.#languageService.currentLanguageEnum)
  );
  user = toSignal(this.user$(), {initialValue: null});

  openChangePasswordDialog(phoneNumber: any): void {
    const dialogRef = this.#dialog.open(ChangePasswordDialogComponent, {
        data: {phoneNumber: phoneNumber}
      }
    );
    dialogRef.afterClosed().subscribe(result => {
    });
  }

  openChangeContactInfoDialog(user: any): void {
    const dialogRef = this.#dialog.open(ChangeContactInfoDialogComponent, {
        data: {user: user}
      }
    );
    dialogRef.afterClosed().subscribe(result => {
    });
  }
}
