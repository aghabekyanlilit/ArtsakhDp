import {ChangeDetectionStrategy, Component, computed, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {MAT_DIALOG_DATA, MatDialogContent, MatDialogRef, MatDialogTitle} from "@angular/material/dialog";
import {MatIconButton} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {NgxExtendedPdfViewerModule} from "ngx-extended-pdf-viewer";
import {MatProgressSpinner} from "@angular/material/progress-spinner";
import {NgIf} from "@angular/common";
import {tap} from "rxjs/operators";
import {HttpClient} from "@angular/common/http";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {DomSanitizer, SafeResourceUrl} from "@angular/platform-browser";
import {MatProgressBar} from "@angular/material/progress-bar";

export class PdfViewerData{
  fileName: string;
  fileSrc: string;
}

@Component({
  selector: 'app-pdf-viewer',
  standalone: true,
  imports: [
    MatDialogTitle,
    MatIconButton,
    MatIcon,
    MatDialogContent,
    NgxExtendedPdfViewerModule,
    MatProgressSpinner,
    NgIf,
    MatProgressBar
  ],
  templateUrl: './pdf-viewer.component.html',
  styleUrl: './pdf-viewer.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PdfViewerComponent implements OnInit{
  readonly dialogRef = inject(MatDialogRef<PdfViewerComponent>);
  readonly http = inject(HttpClient);
  readonly data = inject<PdfViewerData>(MAT_DIALOG_DATA)
  readonly sanitizer = inject(DomSanitizer);
  readonly destroyRef = inject(DestroyRef);
  pdfUrl = signal<SafeResourceUrl | null>(null);
  isLoading = signal(true);
  isIframeLoaded = signal(false);

  ngOnInit() {
    this.http.get(this.data.fileSrc, { responseType: 'blob' })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((blob: any) => {
          let blobUrl = URL.createObjectURL(blob);
          const sanitizedUrl = this.sanitizer.bypassSecurityTrustResourceUrl(blobUrl);
          this.pdfUrl.set(sanitizedUrl);
          this.isLoading.set(false);
        })
      ).subscribe();
  }

  onIframeLoad() {
    this.isIframeLoaded.set(true);
  }

  onNoClick(): void {
    this.dialogRef.close();
  }
}
