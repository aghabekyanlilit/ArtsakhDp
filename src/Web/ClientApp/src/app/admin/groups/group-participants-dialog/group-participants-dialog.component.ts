import { Component, inject, OnInit, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { GroupParticipantResponse } from '../../../web-api-client';
import { TranslateModule } from '@ngx-translate/core';
import { GroupsService } from '../groups.service';

@Component({
  selector: 'app-group-participants-dialog',
  standalone: true,
  imports: [
    MatDialogModule,
    MatButtonModule,
    MatIconModule,
    MatPaginatorModule,
    TranslateModule,
    MatProgressSpinnerModule,
  ],
  templateUrl: './group-participants-dialog.component.html',
  styleUrl: './group-participants-dialog.component.css',
})
export class GroupParticipantsDialogComponent implements OnInit {
  protected readonly data = inject(MAT_DIALOG_DATA);
  protected readonly dialogRef = inject(MatDialogRef<GroupParticipantsDialogComponent>);
  private groupsService = inject(GroupsService);

  participants = signal<GroupParticipantResponse[]>([]);
  isLoading = signal<boolean>(false);

  length = 0;
  pageSize = 5; // Smaller page size for dialog
  pageIndex = 0;
  protected readonly ItemsPerPages = [5, 10, 20];

  ngOnInit() {
    this.loadParticipants();
  }

  loadParticipants() {
    this.isLoading.set(true);
    this.groupsService
      .getGroupParticipants(this.data.conversationId, this.pageIndex + 1, this.pageSize)
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe((res) => {
        this.participants.set(res.items);
        this.length = res.totalCount;
      });
  }

  onPageChange(event: PageEvent) {
    this.pageIndex = event.pageIndex;
    this.pageSize = event.pageSize;
    this.loadParticipants();
  }
}
