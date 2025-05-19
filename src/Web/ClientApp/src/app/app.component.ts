import { Component } from '@angular/core';
import {provideNativeDateAdapter} from "@angular/material/core";

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  providers: [provideNativeDateAdapter()],
})
export class AppComponent {
  title = 'app';
}
