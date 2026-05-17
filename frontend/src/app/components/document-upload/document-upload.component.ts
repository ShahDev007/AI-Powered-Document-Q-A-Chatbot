import { Component, EventEmitter, OnDestroy, OnInit, Output, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DocumentService } from '../../services/document.service';
import { Document } from '../../models/document.models';

@Component({
  selector: 'app-document-upload',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './document-upload.component.html'
})
export class DocumentUploadComponent implements OnInit, OnDestroy {
  @Output() documentsChanged = new EventEmitter<void>();

  documents = signal<Document[]>([]);
  uploading = signal(false);
  dragOver = signal(false);
  error = signal('');

  private pollInterval?: ReturnType<typeof setInterval>;

  constructor(private docService: DocumentService) {}

  ngOnInit() {
    this.loadDocuments();
  }

  loadDocuments() {
    this.docService.getDocuments().subscribe({
      next: docs => {
        this.documents.set(docs);
        this.schedulePollingIfNeeded(docs);
      },
      error: () => {}
    });
  }

  private schedulePollingIfNeeded(docs: Document[]) {
    const hasProcessing = docs.some(d => d.status === 'Processing');
    if (hasProcessing && !this.pollInterval) {
      this.pollInterval = setInterval(() => {
        this.docService.getDocuments().subscribe(updated => {
          this.documents.set(updated);
          if (!updated.some(d => d.status === 'Processing')) {
            clearInterval(this.pollInterval);
            this.pollInterval = undefined;
            this.documentsChanged.emit();
          }
        });
      }, 3000);
    }
  }

  onDragOver(e: DragEvent) {
    e.preventDefault();
    this.dragOver.set(true);
  }

  onDragLeave() {
    this.dragOver.set(false);
  }

  onDrop(e: DragEvent) {
    e.preventDefault();
    this.dragOver.set(false);
    const files = e.dataTransfer?.files;
    if (files?.length) this.uploadFile(files[0]);
  }

  onFileSelected(e: Event) {
    const file = (e.target as HTMLInputElement).files?.[0];
    if (file) this.uploadFile(file);
    (e.target as HTMLInputElement).value = '';
  }

  private uploadFile(file: File) {
    const ext = file.name.split('.').pop()?.toLowerCase();
    if (!['pdf', 'txt', 'md'].includes(ext ?? '')) {
      this.error.set('Only PDF, TXT, and MD files are supported.');
      return;
    }
    if (file.size > 50 * 1024 * 1024) {
      this.error.set('File size exceeds 50 MB.');
      return;
    }

    this.uploading.set(true);
    this.error.set('');

    this.docService.upload(file).subscribe({
      next: doc => {
        this.documents.update(docs => [doc, ...docs]);
        this.uploading.set(false);
        this.schedulePollingIfNeeded([doc]);
      },
      error: err => {
        this.error.set(err.error?.message || 'Upload failed.');
        this.uploading.set(false);
      }
    });
  }

  deleteDocument(id: string) {
    if (!confirm('Delete this document and all its data?')) return;
    this.docService.delete(id).subscribe({
      next: () => {
        this.documents.update(docs => docs.filter(d => d.id !== id));
        this.documentsChanged.emit();
      },
      error: () => this.error.set('Failed to delete document.')
    });
  }

  formatSize(bytes: number): string {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(1) + ' MB';
  }

  ngOnDestroy() {
    if (this.pollInterval) clearInterval(this.pollInterval);
  }
}
