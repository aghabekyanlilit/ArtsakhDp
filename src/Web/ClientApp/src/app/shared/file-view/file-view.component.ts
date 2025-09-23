import {Component, DestroyRef, inject, input, output, signal} from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {FileMetadataResponse} from "../../web-api-client";
import {TranslatePipe} from "@ngx-translate/core";
import {FileSizePipe} from "./file-size.pipe";
import {MatDialog} from "@angular/material/dialog";
import {PdfViewerComponent, PdfViewerData} from "../pdf-viewer/pdf-viewer.component";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {HttpClient} from "@angular/common/http";
import {NgIf} from "@angular/common";
import {DomSanitizer, SafeUrl} from "@angular/platform-browser";
import {MatIconButton} from "@angular/material/button";
import {ImageViewerComponent} from "../image-viewer/image-viewer.component";
import {MatTooltip} from "@angular/material/tooltip";

@Component({
  selector: 'app-file-view',
  standalone: true,
  imports: [MatIcon, TranslatePipe, FileSizePipe, NgIf, MatIconButton, MatTooltip],
  templateUrl: './file-view.component.html',
  styleUrl: './file-view.component.css'
})
export class FileViewComponent {
  readonly file = input<FileMetadataResponse | null>(null);
  readonly hasDelete = input<boolean>(false);
  readonly dialog = inject(MatDialog);
  readonly destroyRef = inject(DestroyRef);
  readonly http = inject(HttpClient);
  readonly sanitizer = inject(DomSanitizer);
  public selectedImage = signal<SafeUrl | null>(null);
  deleteFile = output<string>();

  openFile(): void {
    if(this.file().extenstion === '.pdf') {
      let pdfData = new PdfViewerData();
      pdfData.fileSrc = this.file().copyPath;
      pdfData.fileName = this.file().filename;

      this.dialog.open(PdfViewerComponent, {
        data: pdfData,
        width: '100vw',
        height: '100vh',
        minWidth: '100vw',
        minHeight: '100vh',
        panelClass: 'pdf-dialog'
      }).afterClosed().pipe(
        takeUntilDestroyed(this.destroyRef)
      ).subscribe();
    }
    else{
      this.dialog.open(ImageViewerComponent, {
        data: { filename: this.file().filename, fileUrl: this.file().copyPath },
        panelClass: 'fullscreen-image-dialog',
        backdropClass: 'transparent-backdrop',
        minWidth: '100vw',
        minHeight: '100vh'
      }).afterClosed().pipe(
        takeUntilDestroyed(this.destroyRef)
      ).subscribe();
    }
  }

  closeImage(){
    this.selectedImage.set(null);
  }

  removeFile(){
    this.deleteFile.emit(this.file().id)
  }
}
