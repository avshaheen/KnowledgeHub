import { HttpEventType } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';

import { DocumentsApi } from '../../core/api/documents-api';
import { AuthService } from '../../core/auth/auth.service';
import { CompanyDocument } from '../../core/models';
import { NotificationService } from '../../core/notifications/notification.service';
import { formatBytes, formatRelative } from '../../shared/format';

const POLL_INTERVAL_MS = 2500;

/**
 * The documents the current user may see. Admins also upload, re-process and delete.
 * (The buttons are hidden for employees, but the API checks too: hiding a button is not security.)
 */
@Component({
  selector: 'app-documents-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './documents-page.html',
  styleUrl: './documents-page.css',
})
export class DocumentsPage {
  private readonly api = inject(DocumentsApi);
  private readonly notifications = inject(NotificationService);
  protected readonly auth = inject(AuthService);

  protected readonly documents = signal<CompanyDocument[]>([]);
  protected readonly departments = signal<string[]>([]);
  protected readonly loading = signal(true);

  // Upload form (admins)
  protected readonly selectedFile = signal<File | null>(null);
  protected readonly uploadDepartment = signal('Everyone');
  protected readonly uploadProgress = signal<number | null>(null);
  protected readonly addingSamples = signal(false);

  protected readonly readyCount = computed(() => this.documents().filter((d) => d.status === 'Ready').length);
  private readonly hasWorkInProgress = computed(() =>
    this.documents().some((d) => d.status === 'Pending' || d.status === 'Processing'),
  );

  protected readonly formatBytes = formatBytes;
  protected readonly formatRelative = formatRelative;

  private pollTimer: ReturnType<typeof setTimeout> | undefined;

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.pollTimer));
    this.api.departments().subscribe((list) => this.departments.set(list));
    this.refresh();
  }

  protected refresh(): void {
    clearTimeout(this.pollTimer);
    this.api.list().subscribe({
      next: (docs) => {
        this.documents.set(docs);
        this.loading.set(false);
        // While something is being processed, check again in a moment.
        if (this.hasWorkInProgress()) {
          this.pollTimer = setTimeout(() => this.refresh(), POLL_INTERVAL_MS);
        }
      },
      error: () => this.loading.set(false),
    });
  }

  protected onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFile.set(input.files?.[0] ?? null);
  }

  protected upload(input: HTMLInputElement): void {
    const file = this.selectedFile();
    if (!file) {
      return;
    }
    this.uploadProgress.set(0);

    this.api.upload(file, this.uploadDepartment()).subscribe({
      next: (event) => {
        if (event.type === HttpEventType.UploadProgress && event.total) {
          this.uploadProgress.set(Math.round((event.loaded / event.total) * 100));
        } else if (event.type === HttpEventType.Response) {
          this.notifications.success(`${file.name} uploaded for ${this.uploadDepartment()}. Processing has started.`);
          this.uploadProgress.set(null);
          this.selectedFile.set(null);
          input.value = '';
          this.refresh();
        }
      },
      error: () => this.uploadProgress.set(null),
    });
  }

  protected addSamples(): void {
    this.addingSamples.set(true);
    this.api.addSamples().subscribe({
      next: (result) => {
        this.notifications.success(
          result.added > 0 ? `Added ${result.added} sample documents. Processing has started.` : 'The sample documents are already there.',
        );
        this.addingSamples.set(false);
        this.refresh();
      },
      error: () => this.addingSamples.set(false),
    });
  }

  protected open(doc: CompanyDocument): void {
    this.api.open(doc.id);
  }

  protected reprocess(doc: CompanyDocument): void {
    this.api.reprocess(doc.id).subscribe(() => {
      this.notifications.info(`Re-processing ${doc.fileName}…`);
      this.refresh();
    });
  }

  protected remove(doc: CompanyDocument): void {
    if (!confirm(`Delete "${doc.fileName}"? It will no longer be used for answers.`)) {
      return;
    }
    this.api.delete(doc.id).subscribe(() => {
      this.documents.update((docs) => docs.filter((d) => d.id !== doc.id));
      this.notifications.success(`Deleted ${doc.fileName}`);
    });
  }
}
