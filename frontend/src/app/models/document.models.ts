export type DocumentStatus = 'Processing' | 'Ready' | 'Failed';

export interface Document {
  id: string;
  originalFileName: string;
  contentType: string;
  fileSize: number;
  chunkCount: number;
  status: DocumentStatus;
  errorMessage?: string;
  uploadedAt: string;
}
