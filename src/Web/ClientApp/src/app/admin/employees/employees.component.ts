import {Component, inject, ViewEncapsulation} from '@angular/core';
import {MatTableModule} from "@angular/material/table";
import {MatSidenavModule} from "@angular/material/sidenav";
import {MatButtonModule} from "@angular/material/button";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {MatIconModule} from "@angular/material/icon";
import {MatDivider} from "@angular/material/divider";
import {MatTabsModule} from "@angular/material/tabs";
import {NgTemplateOutlet} from "@angular/common";
import {MatTooltip} from "@angular/material/tooltip";
import {FormsModule, ReactiveFormsModule} from "@angular/forms";
import {MatFormField, MatLabel} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {MatPaginator, PageEvent} from "@angular/material/paginator";
import {ActivatedRoute, Router} from "@angular/router";
import {MatDialog} from "@angular/material/dialog";
import {EmployeePasswordChangeComponent} from "./employee-password-change/employee-password-change.component";
import {ConfirmDialogComponent} from "../../shared/confirm-dialog/confirm-dialog.component";
import {Messages} from "../../core/constants/messages";

@Component({
  selector: 'app-employees',
  standalone: true,
  imports: [MatTableModule, MatSidenavModule, MatButtonModule, TranslatePipe, MatIconModule, MatDivider, MatTabsModule, NgTemplateOutlet, MatTooltip, FormsModule, MatFormField, MatInput, MatLabel, ReactiveFormsModule, MatOption, MatSelect, MatPaginator],
  templateUrl: './employees.component.html',
  styleUrl: './employees.component.css',
  encapsulation: ViewEncapsulation.None
})
export class EmployeesComponent {
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  showFiller = false;
  #dialog = inject(MatDialog);
  #translate = inject(TranslateService);

  displayedColumns: string[] = ['fullname', 'phone', 'email', 'role', 'actions'];

  users = [
    {
      employeeId: '',
      fullname: 'John Doe',
      phone: '+1234567890',
      email: 'john@example.com',
      role: 'Admin',
    },
    {
      employeeId: '',
      fullname: 'Jane Smith',
      phone: '+0987654321',
      email: 'jane@example.com',
      role: 'User',
    }
  ];
  dataSource = [...this.users];

  length = 50;
  pageSize = 10;
  pageIndex = 0;
  pageSizeOptions = [5, 10, 25];

  hidePageSize = false;
  showPageSizeOptions = true;
  showFirstLastButtons = true;
  disabled = false;

  pageEvent: PageEvent;

  handlePageEvent(e: PageEvent) {
    this.pageEvent = e;
    this.length = e.length;
    this.pageSize = e.pageSize;
    this.pageIndex = e.pageIndex;
  }

  setPageSizeOptions(setPageSizeOptionsInput: string) {
    if (setPageSizeOptionsInput) {
      this.pageSizeOptions = setPageSizeOptionsInput.split(',').map(str => +str);
    }
  }

  addEmployee() {
    this.router.navigate(['register'], { relativeTo: this.activatedRoute });
  }

  readonly dialog = inject(MatDialog);

  openChangePasswordDialog(employee: any): void {
    const dialogRef = this.dialog.open(EmployeePasswordChangeComponent, {
      data: {
        employeeId: employee.employeeId,
      name: employee.fullname},
    });

    dialogRef.afterClosed().subscribe(result => {});
  }

  deactivateEmployee(data: any) {
    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(Messages.DEACTIVATE_EMPLOYEE, {name: data.fullname});

    dialogRef
      .afterClosed()
      .pipe()
      .subscribe();
  }
}
