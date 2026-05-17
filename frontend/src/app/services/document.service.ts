import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { Document } from '../models/document.models';

@Injectable({ providedIn: 'root' })
export class DocumentService {
  private readonly base = `${environment.apiUrl}/documents`;

  constructor(private http: HttpClient) {}

  getDocuments() {
    return this.http.get<Document[]>(this.base);
  }

  upload(file: File) {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<Document>(`${this.base}/upload`, form);
  }

  delete(id: string) {
    return this.http.delete(`${this.base}/${id}`);
  }
}
