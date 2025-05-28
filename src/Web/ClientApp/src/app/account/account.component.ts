import {Component, inject} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatCardModule} from "@angular/material/card";
import {MatButton, MatIconButton} from "@angular/material/button";
import {MatListModule} from "@angular/material/list";
import {MatIcon} from "@angular/material/icon";
import {MatDialog} from "@angular/material/dialog";
import {ChangePasswordDialogComponent} from "./change-password-dialog/change-password-dialog.component";
import {ChangeContactInfoDialogComponent} from "./change-contact-info-dialog/change-contact-info-dialog.component";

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

  readonly dialog = inject(MatDialog);

  public user = {
    userId: "",
    name: "Погос Погосян",
    email: "test@gmail.com",
    phone: "+374 97 00 00 00",
  }

  openChangePasswordDialog(userId: any): void {
    const dialogRef = this.dialog.open(ChangePasswordDialogComponent, {
        data: {userId: userId}
      }
    );
    dialogRef.afterClosed().subscribe(result => {
    });
  }

  openChangeContactInfoDialog(user: any): void {
    const dialogRef = this.dialog.open(ChangeContactInfoDialogComponent, {
        data: {user: user}
      }
    );
    dialogRef.afterClosed().subscribe(result => {
    });
  }
}
