import {inject, Injectable, signal} from '@angular/core';
import {FileMetadataResponse} from "../web-api-client";
import {catchError, map, switchMap, tap} from "rxjs/operators";
import {EMPTY, of, Subject, takeUntil} from "rxjs";
import {HttpClient} from "@angular/common/http";
import {DomSanitizer, SafeUrl} from "@angular/platform-browser";
import {SnackbarService} from "../core/services/snackbar.service";
import {TranslateService} from "@ngx-translate/core";
import {MatDialog} from "@angular/material/dialog";
import {ImageCropperDialogComponent} from "../shared/image-cropper-dialog/image-cropper-dialog.component";

@Injectable({
  providedIn: 'root'
})
export class AvatarService {
  #http = inject(HttpClient);
  private _onDestroy = new Subject<void>();
  readonly imageUrl = signal<SafeUrl | null>(null);
  #sanitizer = inject(DomSanitizer);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #dialog = inject(MatDialog);
  constructor() { }

  uploadProfilePhoto(event: any): void {
    if (event.target.files && event.target.files[0]) {
      const dialogRef = this.#dialog.open(ImageCropperDialogComponent, {
        data: { imageChangedEvent: event },
        maxWidth: '95vw',
        maxHeight: '95vh'
      });

      dialogRef.afterClosed().subscribe((croppedBlob: Blob) => {
        if (croppedBlob) {
          const formData = new FormData();
          formData.append('file', croppedBlob, 'profile-photo.png');

          this.#http.post<FileMetadataResponse>('/api/ProfilePhoto', formData).pipe(
            takeUntil(this._onDestroy),
            tap(x => {
              this.loadProfilePhoto();
              this.#snackbar.success(this.#translate.instant('messages.avatarUploadSucceeded'));
            }),
            catchError(err => {
              this.#snackbar.error(this.#translate.instant('messages.avatarUploadFailed'));
              return EMPTY
            })
          ).subscribe();
        }
      });
    }
  }

  changeProfilePhoto(event: any): void {
    if (event.target.files && event.target.files[0]) {
      const dialogRef = this.#dialog.open(ImageCropperDialogComponent, {
        data: { imageChangedEvent: event },
        maxWidth: '95vw',
        maxHeight: '95vh'
      });

      dialogRef.afterClosed().subscribe((croppedBlob: Blob) => {
        if (croppedBlob) {
          const formData = new FormData();
          formData.append('file', croppedBlob, 'profile-photo.png');

          this.#http.put<FileMetadataResponse>('/api/ProfilePhoto', formData).pipe(
            takeUntil(this._onDestroy),
            tap(x => {
              this.loadProfilePhoto();
              this.#snackbar.success(this.#translate.instant('messages.avatarUploadSucceeded'));
            }),
            catchError(err => {
              this.#snackbar.error(this.#translate.instant('messages.avatarUploadFailed'));
              return EMPTY
            })
          ).subscribe();
        }
      });
    }
  }

  loadProfilePhoto() {
    this.#http.get<FileMetadataResponse>('/api/ProfilePhoto').pipe(
      switchMap(metadata => {
        if (!metadata?.id) return of(null);
        return this.#http.get(`/api/FileMetadataEntries/download/${metadata.id}`, {
          responseType: 'blob',
        }).pipe(
          map(blob => URL.createObjectURL(blob)),
          tap(blobUrl => this.imageUrl.set(this.#sanitizer.bypassSecurityTrustUrl(blobUrl)))
        );
      }),
      catchError(err => {
        return of(null);
      })
    ).subscribe();
  }
}
