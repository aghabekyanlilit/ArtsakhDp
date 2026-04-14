import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class LoaderService {
  private activeRequests = 0;

  isLoading = signal(false);

  show() {
    this.activeRequests++;
    setTimeout(() => {
      this.isLoading.set(true);
    }, 0);
  }

  hide() {
    this.activeRequests--;

    if (this.activeRequests <= 0) {
      this.activeRequests = 0;
      setTimeout(() => {
        this.isLoading.set(false);
      }, 0);
    }
  }
}
