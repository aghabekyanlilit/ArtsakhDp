import { Component, DestroyRef, inject, OnInit, signal, Inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  MAT_DIALOG_DATA,
  MatDialog,
  MatDialogModule,
  MatDialogRef,
} from '@angular/material/dialog';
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
import { ConfirmDialogComponent } from '../../shared/confirm-dialog/confirm-dialog.component';
import {
  ConversationsClient,
  ConversationResponse,
  GroupParticipantResponse,
  FileParameter,
  AddGroupParticipantsCommand,
  RemoveGroupParticipantCommand,
  ConversationUsersClient,
  ConversationParticipantsClient,
  DeleteConversationCommand,
  LeaveGroupConversationCommand,
  DeleteGroupPhotoCommand,
} from '../../web-api-client';
import { UserStateService } from '../../core/services/user-state.service';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { LoaderComponent } from '../../shared/loader/loader.component';
import { SnackbarService } from '../../core/services/snackbar.service';
import { WhiteSpaceValidatorService } from '../../core/services/white-space-validator.service';
import { ImageCropperDialogComponent } from '../../shared/image-cropper-dialog/image-cropper-dialog.component';
import { MatProgressSpinner } from '@angular/material/progress-spinner';

@Component({
  selector: 'app-group-settings-dialog',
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
    MatProgressSpinner,
  ],
  templateUrl: './group-settings-dialog.component.html',
  styleUrl: './group-settings-dialog.component.css',
})
export class GroupSettingsDialogComponent implements OnInit {
  dialogRef = inject(MatDialogRef<GroupSettingsDialogComponent>);
  data = inject(MAT_DIALOG_DATA) as {
    conversation: ConversationResponse;
  };
  #dialog = inject(MatDialog);

  #conversationsClient = inject(ConversationsClient);
  #conversationUsersClient = inject(ConversationUsersClient);
  #conversationParticipantsClient = inject(ConversationParticipantsClient);
  #userService = inject(UserStateService);
  #language = inject(LanguageSupportService);
  #destroyRef = inject(DestroyRef);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #whiteSpace = inject(WhiteSpaceValidatorService);

  viewMode = signal<'details' | 'search'>('details');
  loading = signal<boolean>(false);
  membersLoading = signal<boolean>(false);

  conversationId = this.data.conversation.id!;
  members = signal<GroupParticipantResponse[]>([]);
  currentUser = signal<any>(null);
  get isCreator(): boolean {
    return this.data.conversation.isGroupAdmin;
  }
  isCurrentUser(userId: string): boolean {
    return userId === this.currentUser()?.id;
  }

  // Edit Details
  groupNameCtrl = new FormControl(this.data.conversation.displayName || '', [
    Validators.required,
    Validators.maxLength(100),
    this.#whiteSpace.noWhitespaceValidator,
  ]);
  groupPhotoFile = signal<File | null>(null);
  groupPhotoPreview = signal<string | null>(
    this.data.conversation.groupPhoto?.copyPath
      ? `${this.data.conversation.groupPhoto.copyPath}?t=${new Date().getTime()}`
      : null,
  );
  isPhotoDeleted = signal<boolean>(false);

  get isDirty(): boolean {
    const nameChanged = this.groupNameCtrl.value !== (this.data.conversation.displayName || '');
    const photoChanged = this.groupPhotoFile() !== null;
    return nameChanged || photoChanged || this.isPhotoDeleted();
  }

  // Search Add
  searchCtrl = new FormControl('');
  searchResults = signal<GroupParticipantResponse[]>([]);
  selectedUsers = signal<GroupParticipantResponse[]>([]);

  pageNumberSearch = 1;
  pageSizeSearch = 20;
  hasMoreSearch = signal<boolean>(false);
  loadingMoreSearch = signal<boolean>(false);

  ngOnInit() {
    this.fetchMembers();

    this.#userService
      .loadUser()
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe((user) => this.currentUser.set(user));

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
          const results = res.items || [];

          if (pageNumber === 1) {
            this.searchResults.set(results);
          } else {
            this.searchResults.update((curr) => [...curr, ...results]);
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

  fetchMembers() {
    this.membersLoading.set(true);
    this.#conversationParticipantsClient
      .conversationParticipants_GetGroupParticipants(
        this.conversationId,
        this.#language.currentLanguageEnum,
        1,
        999,
      )
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((res) => {
          this.members.set(res.items || []);
          this.membersLoading.set(false);
        }),
        catchError(() => {
          this.membersLoading.set(false);
          return EMPTY;
        }),
      )
      .subscribe();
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
        this.isPhotoDeleted.set(false);
        const reader = new FileReader();
        reader.onload = () => this.groupPhotoPreview.set(reader.result as string);
        reader.readAsDataURL(croppedFile);
      }
    });
  }

  deleteAvatar() {
    if (!this.conversationId) return;

    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {
      data: {
        message: this.#translate.instant('supportChat.confirmDeleteGroupPhoto'),
      },
    });

    dialogRef
      .afterClosed()
      .pipe(
        tap((res) => {
          if (!res) return;

          const cmd = new DeleteGroupPhotoCommand();
          cmd.conversationId = this.conversationId;

          this.loading.set(true);
          this.#conversationsClient
            .conversations_DeleteGroupPhoto(cmd)
            .pipe(
              takeUntilDestroyed(this.#destroyRef),
              tap(() => {
                this.loading.set(false);
                this.groupPhotoFile.set(null);
                this.groupPhotoPreview.set(null);
                this.isPhotoDeleted.set(true);
                if (this.data.conversation.groupPhoto) {
                  this.data.conversation.groupPhoto = undefined;
                }
                this.#snackbar.success(this.#translate.instant('messages.actionSucceeded'));
              }),
              catchError(() => {
                this.loading.set(false);
                this.#snackbar.error(this.#translate.instant('messages.actionFailed'));
                return EMPTY;
              }),
            )
            .subscribe();
        }),
      )
      .subscribe();
  }

  saveGroupDetails() {
    if (this.groupNameCtrl.invalid) return;

    this.loading.set(true);
    let photoParam: FileParameter | null = null;
    const file = this.groupPhotoFile();
    if (file) {
      photoParam = { data: file, fileName: file.name };
    }

    this.#conversationsClient
      .conversations_UpdateGroup(this.conversationId, this.groupNameCtrl.value, photoParam)
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap(() => {
          this.loading.set(false);
          this.dialogRef.close(true); // Signify a reload is needed
        }),
        catchError(() => {
          this.loading.set(false);
          return EMPTY;
        }),
      )
      .subscribe();
  }

  removeMember(userId: string) {
    if (!this.isCreator || this.isCurrentUser(userId)) return;

    const member = this.members().find((m) => m.userId === userId);
    const fullName = member?.fullName || '';

    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {
      data: {
        message: this.#translate.instant('supportChat.confirmRemoveMember', { fullName }),
      },
    });

    dialogRef.afterClosed().subscribe((result) => {
      if (result) {
        const cmd = new RemoveGroupParticipantCommand();
        cmd.conversationId = this.conversationId;
        cmd.userId = userId;

        this.loading.set(true);
        this.#conversationParticipantsClient
          .conversationParticipants_RemoveParticipant(cmd)
          .pipe(
            takeUntilDestroyed(this.#destroyRef),
            tap(() => {
              this.loading.set(false);
              this.fetchMembers(); // refresh local list seamlessly
            }),
            catchError(() => {
              this.loading.set(false);
              return EMPTY;
            }),
          )
          .subscribe();
      }
    });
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

  isGroupMember(user: GroupParticipantResponse): boolean {
    return !!this.members().find((m) => m.userId === user.userId);
  }

  addParticipants() {
    if (this.selectedUsers().length === 0) return;

    const cmd = new AddGroupParticipantsCommand();
    cmd.conversationId = this.conversationId;
    cmd.userIds = this.selectedUsers().map((u) => u.userId!);

    this.loading.set(true);
    this.#conversationParticipantsClient
      .conversationParticipants_AddParticipants(cmd)
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap(() => {
          this.loading.set(false);
          this.selectedUsers.set([]);
          this.viewMode.set('details');
          this.fetchMembers(); // Refresh the list
        }),
        catchError(() => {
          this.loading.set(false);
          return EMPTY;
        }),
      )
      .subscribe();
  }

  deleteGroup() {
    if (!this.conversationId) return;

    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant('supportChat.confirmDeleteGroup');

    dialogRef
      .afterClosed()
      .pipe(
        tap((res) => {
          if (!res) return;

          const cmd = new DeleteConversationCommand();
          cmd.conversationId = this.conversationId;

          this.loading.set(true);
          this.#conversationsClient
            .conversations_DeleteConversation(cmd)
            .pipe(
              takeUntilDestroyed(this.#destroyRef),
              tap(() => {
                this.loading.set(false);
                this.dialogRef.close('deleted');
              }),
              catchError(() => {
                this.loading.set(false);
                return EMPTY;
              }),
            )
            .subscribe();
        }),
      )
      .subscribe();
  }

  leaveGroup() {
    if (!this.conversationId) return;

    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant('supportChat.confirmLeaveGroup');

    dialogRef
      .afterClosed()
      .pipe(
        tap((res) => {
          if (!res) return;

          const cmd = new LeaveGroupConversationCommand();
          cmd.conversationId = this.conversationId;

          this.loading.set(true);
          this.#conversationParticipantsClient
            .conversationParticipants_LeaveGroup(cmd)
            .pipe(
              takeUntilDestroyed(this.#destroyRef),
              tap(() => {
                this.loading.set(false);
                this.dialogRef.close('left');
              }),
              catchError(() => {
                this.loading.set(false);
                return EMPTY;
              }),
            )
            .subscribe();
        }),
      )
      .subscribe();
  }
}
