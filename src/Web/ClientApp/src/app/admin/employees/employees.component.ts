import {Component, inject, OnInit, signal, ViewChild, ViewEncapsulation} from '@angular/core';
import {MatTableDataSource, MatTableModule} from "@angular/material/table";
import {MatSidenavModule} from "@angular/material/sidenav";
import {MatButtonModule} from "@angular/material/button";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {MatIconModule} from "@angular/material/icon";
import {MatDivider} from "@angular/material/divider";
import {MatTabsModule} from "@angular/material/tabs";
import {NgFor, NgTemplateOutlet} from "@angular/common";
import {MatTooltip} from "@angular/material/tooltip";
import {FormsModule, ReactiveFormsModule} from "@angular/forms";
import {MatFormField, MatLabel} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {MatPaginator, PageEvent} from "@angular/material/paginator";
import {ActivatedRoute, Router, RouterLink} from "@angular/router";
import {MatDialog} from "@angular/material/dialog";
import {EmployeePasswordChangeComponent} from "./employee-password-change/employee-password-change.component";
import {ConfirmDialogComponent} from "../../shared/confirm-dialog/confirm-dialog.component";
import {Messages} from "../../core/constants/messages";
import {concatMap, filter, finalize, Subject, takeUntil} from "rxjs";
import {map, tap} from "rxjs/operators";
import {EmployeesResponse} from "../../resolvers/employees/employees.resolver";
import {EmployeesService} from "./employees.service";
import {MatMenuModule} from "@angular/material/menu";
import {MatCheckboxModule} from "@angular/material/checkbox";

@Component({
  selector: 'app-employees',
  standalone: true,
  imports: [MatTableModule, MatSidenavModule, MatButtonModule, TranslatePipe, MatIconModule, MatDivider, MatTabsModule, NgTemplateOutlet, MatTooltip, FormsModule, MatFormField, MatInput, MatLabel, ReactiveFormsModule, MatOption, MatSelect, MatPaginator, MatMenuModule, MatCheckboxModule, NgFor],
  templateUrl: './employees.component.html',
  styleUrl: './employees.component.css',
  encapsulation: ViewEncapsulation.None
})
export class EmployeesComponent implements OnInit {
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  showFiller = false;
  #dialog = inject(MatDialog);
  #translate = inject(TranslateService);
  #employee = inject(EmployeesService);

  private _onDestroy = new Subject<void>();
  isLoading = false;
  columnDefinitions = [
    { def: "fullname", visible: true },
    { def: "phone", visible: true },
    { def: "email", visible: true },
    { def: "role", visible: true },
    { def: "actions", visible: true }
  ];

  getDisplayedColumns(): string[] {
    return this.columnDefinitions.filter(cd => cd.visible).map(cd => cd.def);
  }
  dataSource = new MatTableDataSource<EmployeesResponse>([]);
  selectedIndex = signal<number>(0);

  @ViewChild(MatPaginator) paginator: MatPaginator;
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
    this.isLoading = true;
    this.pageEvent = e;
    this.length = e.length;
    this.pageSize = e.pageSize;
    this.pageIndex = e.pageIndex;

    // Update query params
    this.#router.navigate([], {
      relativeTo: this.#activatedRoute,
      queryParams: {
        pageNumber: this.pageIndex + 1,
        pageSize: this.pageSize
      },
      queryParamsHandling: 'merge' // merge with existing query params
    });
    this.isLoading = false;
  }

  onTabChange(index: number) {
    const route = index === 1 ? 'inactive' : 'active';
    this.#router.navigate(['/employees', route]);
  }

  ngOnInit() {
    const isDisabled = this.#activatedRoute.snapshot.data['isDisabled'];
    this.selectedIndex.set(isDisabled ? 1 : 0);

    this.#activatedRoute.data.pipe(
      takeUntil(this._onDestroy),
      map((data: any) => data.paginatedList),
      tap(data => {
        if (!this.dataSource) {
          this.dataSource = new MatTableDataSource<any>(data.items);
        } else {
          this.dataSource.data = data.items;
        }
        const queryParams = this.#activatedRoute.snapshot.queryParams;
        this.pageSize = queryParams['pageSize'] || 5;
        this.pageIndex = data.pageNumber - 1;
        this.length = data.totalCount;
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }

  addEmployee() {
    this.#router.navigate(['../register'], {relativeTo: this.#activatedRoute});
  }

  updateEmployee(id: string) {
    this.#router.navigate([`../${id}`, 'update'], {relativeTo: this.#activatedRoute});
  }

  openChangePasswordDialog(employee: any): void {
    const dialogRef = this.#dialog.open(EmployeePasswordChangeComponent, {
      data: {
        userId: employee.id,
        name: employee.fullName
      },
    });
    dialogRef.afterClosed().pipe(
      takeUntil(this._onDestroy),
      filter(res => !!res),
      concatMap(_ => {
        this.#router.navigated = false;
        return this.#router.navigate([], { queryParams: this.#activatedRoute.snapshot.queryParams });
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }

  disableEmployee(data: any) {
    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(Messages.DISABLE_EMPLOYEE, {name: data.fullName});

    dialogRef.afterClosed().pipe(
      takeUntil(this._onDestroy),
      filter(res => !!res),
      concatMap(x=> this.#employee.disable(data.id)),
      concatMap(_ => {
        this.#router.navigated = false;
        return this.#router.navigate([], { queryParams: this.#activatedRoute.snapshot.queryParams });
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }
   restoreEmployee(data: any) {
     const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
     dialogRef.componentInstance.message = this.#translate.instant(Messages.RESTORE_EMPLOYEE, {name: data.fullName});

     dialogRef.afterClosed().pipe(
       takeUntil(this._onDestroy),
       filter(res => !!res),
       concatMap(x=> this.#employee.enable(data.id)),
       concatMap(_ => {
         this.#router.navigated = false;
         return this.#router.navigate([], { queryParams: this.#activatedRoute.snapshot.queryParams });
       }),
       finalize(() => this.isLoading = false)
     ).subscribe();
   }
}
