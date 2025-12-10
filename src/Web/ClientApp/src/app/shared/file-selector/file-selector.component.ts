import {Component, ElementRef, EventEmitter, Input, OnInit, Output, ViewChild} from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {TranslatePipe} from "@ngx-translate/core";
import {MatButton, MatIconButton} from "@angular/material/button";
import {NgIf} from "@angular/common";
import {FileParameter} from "../../web-api-client";
import {FileSizePipe} from "../file-view/file-size.pipe";
import {MatTooltip} from "@angular/material/tooltip";
import {DropzoneDirective} from "./dropzone.drictive";

@Component({
  selector: 'app-file-selector',
  standalone: true,
  imports: [
    DropzoneDirective,
    MatIcon,
    TranslatePipe,
    MatButton,
    NgIf,
    MatIconButton,
    FileSizePipe,
    MatTooltip
  ],
  templateUrl: './file-selector.component.html',
  styleUrl: './file-selector.component.css'
})
export class FileSelectorComponent {
  /** Link text */
  @Input() fileInfoText = '';

  /** File extension that accepted, same as 'accept' of <input type="file" />. By the default, it's set to 'image/*'. */
  //@Input() accept = "image/*";

  /** Allow you to add handler after its completion. Bubble up response text from remote. */
  @Output() filesChanged = new EventEmitter<FileParameter[]>();

  files: Array<FileParameter> = [];
  @ViewChild('fileInput') fileInput: ElementRef;

  onDrop(files: FileList) {
    for (let index = 0; index < files.length; index++) {
      const file = files[index];
      this.files.push({fileName: file.name, data: file});
    }
    this.emitFiles();
  }

  onClick() {
    this.fileInput.nativeElement.onchange = () => {
      for (let index = 0; index < this.fileInput.nativeElement.files.length; index++) {
        const file = this.fileInput.nativeElement.files[index];
        this.files.push({fileName: file.name, data: file});
      }
      this.emitFiles();
    };
    this.fileInput.nativeElement.click();
  }

  cancelFile(file: FileParameter) {
    this.removeFileFromArray(file);
  }

  private removeFileFromArray(file: FileParameter) {
    const index = this.files.indexOf(file);
    if (index > -1) {
      this.files.splice(index, 1);
    }
    this.emitFiles();
  }

  emitFiles(): void {
    this.filesChanged.emit(this.files);
  }

  resetFiles() {
    this.files = [];
    this.emitFiles();
  }
}

