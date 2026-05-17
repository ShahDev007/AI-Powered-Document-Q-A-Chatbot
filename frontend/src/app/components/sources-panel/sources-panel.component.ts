import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Source } from '../../models/chat.models';

@Component({
  selector: 'app-sources-panel',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './sources-panel.component.html'
})
export class SourcesPanelComponent {
  @Input() sources: Source[] = [];
  @Input() loading = false;

  expandedId: string | null = null;

  toggle(id: string) {
    this.expandedId = this.expandedId === id ? null : id;
  }

  scoreColor(score: number): string {
    if (score >= 0.8) return '#a6e3a1';
    if (score >= 0.6) return '#f9e2af';
    return '#89dceb';
  }

  scoreLabel(score: number): string {
    if (score >= 0.8) return 'High';
    if (score >= 0.6) return 'Medium';
    return 'Low';
  }
}
