import { Component, Inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { TranslateModule } from '@ngx-translate/core';
import { ImageCropperComponent, ImageCroppedEvent } from 'ngx-image-cropper';

export interface ImageCropperDialogData {
  imageChangedEvent?: Event;
  imageFile?: File;
}

@Component({
  selector: 'app-image-cropper-dialog',
  standalone: true,
  imports: [
    CommonModule,
    MatDialogModule,
    MatButtonModule,
    TranslateModule,
    ImageCropperComponent
  ],
  templateUrl: './image-cropper-dialog.component.html',
  styleUrl: './image-cropper-dialog.component.css'
})
export class ImageCropperDialogComponent {
  croppedImage: Blob | null = null;
  loading = true;
  format: 'png' | 'jpeg' | 'webp' | 'bmp' | 'ico' = 'png';

  constructor(
    public dialogRef: MatDialogRef<ImageCropperDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public data: ImageCropperDialogData
  ) {
    this.detectFormat();
  }

  private detectFormat() {
    let fileName = '';
    if (this.data.imageFile) {
      fileName = this.data.imageFile.name;
    } else if (this.data.imageChangedEvent) {
      const input = this.data.imageChangedEvent.target as HTMLInputElement;
      if (input.files && input.files[0]) {
        fileName = input.files[0].name;
      }
    }

    if (fileName) {
      const extension = fileName.split('.').pop()?.toLowerCase();
      if (extension === 'jpg' || extension === 'jpeg') {
        this.format = 'jpeg';
      } else if (extension === 'webp') {
        this.format = 'webp';
      } else if (extension === 'png') {
        this.format = 'png';
      }
    }
  }

  imageCropped(event: ImageCroppedEvent) {
    if (event.blob) {
      this.croppedImage = event.blob;
    }
  }

  imageLoaded() {
    this.loading = false;
  }

  cropperReady() {
    this.loading = false;
  }

  loadImageFailed() {
    // Handle error
    this.loading = false;
  }

  onCancel(): void {
    this.dialogRef.close();
  }

  onSave(): void {
    if (this.croppedImage) {
      this.dialogRef.close(this.croppedImage);
    } else {
      this.dialogRef.close();
    }
  }
}
