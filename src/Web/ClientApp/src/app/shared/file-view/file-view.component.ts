import {Component, input} from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {FileMetadataResponse} from "../../web-api-client";
import {TranslatePipe} from "@ngx-translate/core";
import {FileSizePipe} from "./file-size.pipe";

@Component({
  selector: 'app-file-view',
  standalone: true,
  imports: [MatIcon, TranslatePipe, FileSizePipe],
  templateUrl: './file-view.component.html',
  styleUrl: './file-view.component.css'
})
export class FileViewComponent {
  readonly file = input<FileMetadataResponse | null>(null);

}
