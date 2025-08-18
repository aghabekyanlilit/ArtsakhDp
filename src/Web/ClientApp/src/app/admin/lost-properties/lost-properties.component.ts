import { Component } from '@angular/core';
import {MatTab, MatTabGroup, MatTabLink, MatTabNav, MatTabNavPanel} from "@angular/material/tabs";
import {RouterLink, RouterLinkActive, RouterOutlet} from "@angular/router";
import {NotificationSendingType} from "../../web-api-client";
import {DatePipe, NgForOf} from "@angular/common";
import {FormsModule, ReactiveFormsModule} from "@angular/forms";
import {MatButton, MatIconButton} from "@angular/material/button";
import {
  MatCell,
  MatCellDef,
  MatColumnDef,
  MatHeaderCell,
  MatHeaderRow,
  MatHeaderRowDef,
  MatRow, MatRowDef, MatTable
} from "@angular/material/table";
import {
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
  MatEndDate,
  MatStartDate
} from "@angular/material/datepicker";
import {MatDrawer, MatDrawerContainer} from "@angular/material/sidenav";
import {MatFormField, MatLabel, MatSuffix} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {MatOption} from "@angular/material/autocomplete";
import {MatPaginator} from "@angular/material/paginator";
import {MatSelect} from "@angular/material/select";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {TranslatePipe} from "@ngx-translate/core";

@Component({
  selector: 'app-lost-properties',
  standalone: true,
  imports: [
    MatTabGroup,
    RouterOutlet,
    MatTab,
    MatTabNav,
    MatTabLink,
    MatTabNavPanel,
    RouterLink,
    DatePipe,
    FormsModule,
    MatButton,
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatDateRangeInput,
    MatDateRangePicker,
    MatDatepickerToggle,
    MatDrawer,
    MatDrawerContainer,
    MatEndDate,
    MatFormField,
    MatHeaderCell,
    MatHeaderRow,
    MatHeaderRowDef,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatOption,
    MatPaginator,
    MatRow,
    MatRowDef,
    MatSelect,
    MatStartDate,
    MatSuffix,
    MatTable,
    NgForOf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    RouterLinkActive
  ],
  templateUrl: './lost-properties.component.html',
  styleUrl: './lost-properties.component.css'
})
export class LostPropertiesComponent {
  links = [
    {name: 'buildings', icon: 'domain'},
    {name: 'lands', icon: 'terrain'},
    {name: 'movable-properties', icon: 'local_shipping'},
    {name: 'legal-entities', icon: 'badge'}
  ];
  activeLink = this.links[0].name;
  protected readonly NotificationSendingType = NotificationSendingType;
  protected readonly sendingType = NotificationSendingType;
}
