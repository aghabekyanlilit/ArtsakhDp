import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatDialogRef, MatDialogModule, MatDialog } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatTooltipModule } from '@angular/material/tooltip';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { catchError, debounceTime, switchMap, tap } from 'rxjs/operators';
import { EMPTY } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  ConversationsClient,
  GroupParticipantResponse,
  FileParameter,
  ConversationUsersClient,
} from '../../web-api-client';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { LoaderComponent } from '../../shared/loader/loader.component';
import { SnackbarService } from '../../core/services/snackbar.service';
import { WhiteSpaceValidatorService } from '../../core/services/white-space-validator.service';
import { ImageCropperDialogComponent } from '../../shared/image-cropper-dialog/image-cropper-dialog.component';

@Component({
  selector: 'app-create-group-dialog',
  standalone: true,
  imports: [
    CommonModule,
    MatDialogModule,
    MatButtonModule,
    MatIconModule,
    MatInputModule,
    MatFormFieldModule,
    MatCheckboxModule,
    MatTooltipModule,
    ReactiveFormsModule,
    TranslateModule,
    LoaderComponent,
  ],
  templateUrl: './create-group-dialog.component.html',
  styleUrl: './create-group-dialog.component.css',
})
export class CreateGroupDialogComponent implements OnInit {
  dialogRef = inject(MatDialogRef<CreateGroupDialogComponent>);
  #conversationUsersClient = inject(ConversationUsersClient);
  #conversationClient = inject(ConversationsClient);
  #language = inject(LanguageSupportService);
  #destroyRef = inject(DestroyRef);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #whiteSpace = inject(WhiteSpaceValidatorService);
  #dialog = inject(MatDialog);

  step = signal<number>(1);
  loading = signal<boolean>(false);
  error = signal<boolean>(false);

  searchCtrl = new FormControl('');
  searchResults = signal<GroupParticipantResponse[]>([]);
  selectedUsers = signal<GroupParticipantResponse[]>([]);

  groupNameCtrl = new FormControl('', [
    Validators.required,
    Validators.maxLength(100),
    this.#whiteSpace.noWhitespaceValidator,
  ]);
  groupPhotoFile = signal<File | null>(null);
  groupPhotoPreview = signal<string | null>(null);

  pageNumberSearch = 1;
  pageSizeSearch = 20;
  hasMoreSearch = signal<boolean>(false);
  loadingMoreSearch = signal<boolean>(false);

  ngOnInit() {
    this.searchCtrl.valueChanges
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        debounceTime(300),
        tap(() => {
          this.loading.set(true);
          this.pageNumberSearch = 1;
          this.searchResults.set([]);
          this.hasMoreSearch.set(false);
        }),
        switchMap((query) => {
          if (!query) {
            this.searchResults.set([]);
            this.loading.set(false);
            return EMPTY;
          }
          return this.fetchUsers(query, this.pageNumberSearch);
        }),
      )
      .subscribe();
  }

  fetchUsers(query: string, pageNumber: number) {
    return this.#conversationUsersClient
      .conversationUsers_SearchPeople(
        query,
        this.#language.currentLanguageEnum,
        pageNumber,
        this.pageSizeSearch,
      )
      .pipe(
        tap((res) => {
          if (pageNumber === 1) {
            this.searchResults.set(res.items || []);
          } else {
            this.searchResults.update((curr) => [...curr, ...(res.items || [])]);
          }
          this.hasMoreSearch.set(res.hasNextPage || false);
          this.loading.set(false);
          this.loadingMoreSearch.set(false);
        }),
        catchError(() => {
          this.loading.set(false);
          this.loadingMoreSearch.set(false);
          return EMPTY;
        }),
      );
  }

  onScrollSearch(event: any) {
    const el = event.target;
    // Check if we typed something and scroller is near bottom
    const isNearBottom = el.scrollTop + el.clientHeight >= el.scrollHeight - 50;
    if (
      isNearBottom &&
      !this.loading() &&
      !this.loadingMoreSearch() &&
      this.hasMoreSearch() &&
      this.searchCtrl.value
    ) {
      this.loadingMoreSearch.set(true);
      this.pageNumberSearch++;
      this.fetchUsers(this.searchCtrl.value, this.pageNumberSearch)
        .pipe(takeUntilDestroyed(this.#destroyRef))
        .subscribe();
    }
  }

  toggleSelection(user: GroupParticipantResponse) {
    const current = this.selectedUsers();
    const isSelected = current.find((u) => u.userId === user.userId);
    if (isSelected) {
      this.selectedUsers.set(current.filter((u) => u.userId !== user.userId));
    } else {
      this.selectedUsers.set([...current, user]);
      // Clear search state when a user is selected
      this.searchCtrl.setValue('', { emitEvent: true });
      this.searchResults.set([]);
    }
  }

  isSelected(user: GroupParticipantResponse): boolean {
    return !!this.selectedUsers().find((u) => u.userId === user.userId);
  }

  nextStep() {
    if (this.selectedUsers().length > 0) {
      this.step.set(2);
    }
  }

  prevStep() {
    this.step.set(1);
  }

  onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    const allowedExtensions = ['jpg', 'jpeg', 'png', 'webp'];
    const maxSizeMB = 5;
    const extension = file.name.split('.').pop()?.toLowerCase() || '';

    if (!allowedExtensions.includes(extension)) {
      this.#snackbar.error(this.#translate.instant('messages.unsupportedFileFormat'));
      return;
    }

    if (file.size > maxSizeMB * 1024 * 1024) {
      this.#snackbar.error(this.#translate.instant('messages.fileTooLarge'));
      return;
    }

    const dialogRef = this.#dialog.open(ImageCropperDialogComponent, {
      data: { imageChangedEvent: event },
      maxWidth: '95vw',
      maxHeight: '95vh',
    });

    dialogRef.afterClosed().subscribe((croppedBlob: Blob) => {
      if (croppedBlob) {
        // Convert Blob to File, keeping original name but updating extension if needed
        const extension = croppedBlob.type.split('/')[1] || 'png';
        const nameParts = file.name.split('.');
        nameParts.pop();
        const newName = `${nameParts.join('.')}.${extension}`;

        const croppedFile = new File([croppedBlob], newName, {
          type: croppedBlob.type,
          lastModified: Date.now(),
        });

        this.groupPhotoFile.set(croppedFile);
        const reader = new FileReader();
        reader.onload = () => this.groupPhotoPreview.set(reader.result as string);
        reader.readAsDataURL(croppedFile);
      }
    });
  }

  createGroup() {
    if (this.groupNameCtrl.invalid || this.selectedUsers().length === 0) return;

    this.loading.set(true);

    let photoParam: FileParameter | null = null;
    const file = this.groupPhotoFile();
    if (file) {
      photoParam = {
        data: file,
        fileName: file.name,
      };
    }

    const participantIds = this.selectedUsers().map((u) => u.userId!);

    this.#conversationClient
      .conversations_CreateGroup(this.groupNameCtrl.value, photoParam, participantIds)
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((newGroupId) => {
          this.loading.set(false);
          this.dialogRef.close(newGroupId);
        }),
        catchError(() => {
          this.loading.set(false);
          this.error.set(true);
          return EMPTY;
        }),
      )
      .subscribe();
  }
}
