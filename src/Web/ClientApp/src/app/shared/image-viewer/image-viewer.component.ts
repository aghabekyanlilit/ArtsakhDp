import {Component, computed, DestroyRef, inject, input, Input, OnInit, signal} from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {MatIconButton} from "@angular/material/button";
import {MatProgressSpinner} from "@angular/material/progress-spinner";
import {NgIf} from "@angular/common";
import {HttpClient} from "@angular/common/http";
import {tap} from "rxjs/operators";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {MAT_DIALOG_DATA, MatDialog, MatDialogRef} from "@angular/material/dialog";
import {DomSanitizer, SafeUrl} from "@angular/platform-browser";

@Component({
  selector: 'app-image-viewer',
  standalone: true,
  imports: [
    MatIcon,
    MatIconButton,
    MatProgressSpinner,
    NgIf
  ],
  templateUrl: './image-viewer.component.html',
  styleUrl: './image-viewer.component.css'
})
export class ImageViewerComponent implements OnInit{
  readonly http = inject(HttpClient);
  readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject(MatDialogRef<ImageViewerComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  readonly sanitizer = inject(DomSanitizer);

  imageUrl = signal<SafeUrl | null>(null);
  isLoading = signal(true);

  ngOnInit(){
    this.http.get(this.data.fileUrl, { responseType: 'blob',
      // headers: new HttpHeaders({
      //   Authorization: `Bearer ${token}`
      // })
    }).pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(blob=>{
        const objectUrl = URL.createObjectURL(blob);
        this.imageUrl.set(this.sanitizer.bypassSecurityTrustUrl(objectUrl));
        this.isLoading.set(false);
      })
    ).subscribe();
  }

  closeImage(): void {
    this.dialogRef.close();
  }
}
