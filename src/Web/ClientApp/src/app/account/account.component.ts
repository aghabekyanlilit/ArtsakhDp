import { Component, computed, inject, OnInit } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { MatCardModule } from '@angular/material/card';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatListModule } from '@angular/material/list';
import { MatIcon } from '@angular/material/icon';
import { MatDialog } from '@angular/material/dialog';
import { ChangePasswordDialogComponent } from './change-password-dialog/change-password-dialog.component';
import { toSignal } from '@angular/core/rxjs-interop';
import { LanguageSupportService } from '../core/services/language-support.service';
import { ChangePhoneNumberDialogComponent } from './change-phone-number-dialog/change-phone-number-dialog.component';
import { ChangeEmailDialogComponent } from './change-email-dialog/change-email-dialog.component';
import { LoaderComponent } from '../shared/loader/loader.component';
import { AvatarService } from './avatar.service';
import { UserStateService } from '../core/services/user-state.service';
import { VerifyIdentityDialogComponent } from './verify-identity-dialog/verify-identity-dialog.component';
import { filter, switchMap, tap } from 'rxjs';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { ConfirmDialogComponent } from '../shared/confirm-dialog/confirm-dialog.component';
import { TranslateService } from '@ngx-translate/core';

@Component({
  selector: 'app-account',
  standalone: true,
  imports: [
    TranslatePipe,
    MatCardModule,
    MatButton,
    MatListModule,
    MatIcon,
    MatIconButton,
    LoaderComponent,
  ],
  templateUrl: './account.component.html',
  styleUrl: './account.component.css',
})
export class AccountComponent implements OnInit {
  #dialog = inject(MatDialog);
  #userService = inject(UserStateService);
  #languageService = inject(LanguageSupportService);
  #avatar = inject(AvatarService);
  #oidcSecurityService = inject(OidcSecurityService);
  #translate = inject(TranslateService);

  readonly imageUrl = this.#avatar.imageUrl;

  private user$ = computed(() =>
    this.#userService.loadUser(),
  );
  user = toSignal(this.user$(), { initialValue: null });

  isSuperAdmin = computed(() => {
    const user = this.user();
    return user?.roles?.includes('SuperAdmin') ?? false;
  });

  ngOnInit() {
    this.loadProfilePhoto();
  }

  openChangePasswordDialog(phoneNumber: any): void {
    const dialogRef = this.#dialog.open(ChangePasswordDialogComponent, {
      data: { phoneNumber: phoneNumber, isSuperAdmin: this.isSuperAdmin() },
      disableClose: true,
      width: '450px',
    });
    dialogRef.afterClosed().subscribe();
  }

  openChangeEmailDialog(user: any): void {
    const subscriberId = this.generateGUID();
    const dialogRef = this.#dialog.open(VerifyIdentityDialogComponent, {
      width: '600px',
      data: { type: 'email' },
      disableClose: true,
    });

    dialogRef
      .afterClosed()
      .pipe(
        filter((result) => !!result),
        switchMap(() => {
          const changeDialogRef = this.#dialog.open(ChangeEmailDialogComponent, {
            width: '500px',
            data: { user: user, subscriberId },
            disableClose: true,
          });
          return changeDialogRef.afterClosed();
        }),
        tap((result) => {
          if (result) {
            this.logout();
          }
        }),
      )
      .subscribe();
  }

  openChangePhoneNumberDialog(user: any): void {
    const subscriberId = this.generateGUID();
    const dialogRef = this.#dialog.open(VerifyIdentityDialogComponent, {
      width: '600px',
      data: { type: 'phone' },
      disableClose: true,
    });

    dialogRef
      .afterClosed()
      .pipe(
        filter((result) => !!result),
        switchMap(() => {
          const changeDialogRef = this.#dialog.open(ChangePhoneNumberDialogComponent, {
            width: '500px',
            data: { user: user, subscriberId },
            disableClose: true,
          });
          return changeDialogRef.afterClosed();
        }),
        tap((result) => {
          if (result) {
            this.logout();
          }
        }),
      )
      .subscribe();
  }

  uploadProfilePhoto(event: any): void {
    this.#avatar.uploadProfilePhoto(event);
  }

  changeProfilePhoto(event: any): void {
    this.#avatar.changeProfilePhoto(event);
  }

  deleteProfilePhoto(): void {
    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {
      data: {
        message: this.#translate.instant('supportChat.confirmDeleteGroupPhoto'), // Using existing generic delete photo confirmation for now if specific one doesn't exist
      },
    });

    dialogRef.afterClosed().subscribe((result) => {
      if (result) {
        this.#avatar.deleteProfilePhoto();
      }
    });
  }

  loadProfilePhoto() {
    this.#avatar.loadProfilePhoto();
  }

  generateGUID(): string {
    return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
      const r = (Math.random() * 16) | 0;
      const v = c === 'x' ? r : (r & 0x3) | 0x8;
      return v.toString(16);
    });
  }

  logout() {
    localStorage.setItem('logout', Date.now().toString());
    this.#oidcSecurityService.logoff().subscribe();
  }
}
