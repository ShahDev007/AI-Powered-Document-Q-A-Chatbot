import { Component, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../services/auth.service';
import { DocumentUploadComponent } from '../document-upload/document-upload.component';
import { ChatComponent } from '../chat/chat.component';
import { SourcesPanelComponent } from '../sources-panel/sources-panel.component';
import { Source } from '../../models/chat.models';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, DocumentUploadComponent, ChatComponent, SourcesPanelComponent],
  templateUrl: './dashboard.component.html'
})
export class DashboardComponent {
  sources = signal<Source[]>([]);
  showSources = signal(true);

  constructor(public auth: AuthService) {}

  onSourcesChanged(sources: Source[]) {
    this.sources.set(sources);
  }

  logout() {
    this.auth.logout();
  }
}
