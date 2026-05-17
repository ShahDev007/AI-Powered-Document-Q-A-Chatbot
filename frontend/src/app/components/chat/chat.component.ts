import {
  AfterViewChecked, Component, ElementRef, EventEmitter,
  OnInit, Output, ViewChild, signal
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ChatService } from '../../services/chat.service';
import { ChatMessage, Conversation, Source } from '../../models/chat.models';

@Component({
  selector: 'app-chat',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './chat.component.html',
  styleUrls: ['./chat.component.scss']
})
export class ChatComponent implements OnInit, AfterViewChecked {
  @Output() sourcesChanged = new EventEmitter<Source[]>();
  @ViewChild('messagesEnd') messagesEnd!: ElementRef;

  conversations = signal<Conversation[]>([]);
  messages = signal<ChatMessage[]>([]);
  activeConversationId = signal<string | null>(null);
  question = signal('');
  sending = signal(false);
  loadingMessages = signal(false);
  showConversations = signal(false);

  private shouldScroll = false;

  constructor(private chatService: ChatService) {}

  ngOnInit() {
    this.loadConversations();
  }

  ngAfterViewChecked() {
    if (this.shouldScroll) {
      this.scrollToBottom();
      this.shouldScroll = false;
    }
  }

  loadConversations() {
    this.chatService.getConversations().subscribe({
      next: convs => this.conversations.set(convs),
      error: () => {}
    });
  }

  selectConversation(id: string) {
    if (this.activeConversationId() === id) return;
    this.activeConversationId.set(id);
    this.showConversations.set(false);
    this.loadMessages(id);
  }

  newConversation() {
    this.activeConversationId.set(null);
    this.messages.set([]);
    this.sourcesChanged.emit([]);
    this.showConversations.set(false);
  }

  private loadMessages(conversationId: string) {
    this.loadingMessages.set(true);
    this.chatService.getMessages(conversationId).subscribe({
      next: msgs => {
        this.messages.set(msgs);
        this.loadingMessages.set(false);
        this.shouldScroll = true;
        // Show sources of last assistant message
        const lastAssistant = [...msgs].reverse().find(m => m.role === 'assistant');
        if (lastAssistant) this.sourcesChanged.emit(lastAssistant.sources);
      },
      error: () => this.loadingMessages.set(false)
    });
  }

  send() {
    const q = this.question().trim();
    if (!q || this.sending()) return;

    this.question.set('');
    this.sending.set(true);
    this.sourcesChanged.emit([]);

    // Optimistic user message
    const tempUser: ChatMessage = {
      id: 'temp-' + Date.now(),
      role: 'user',
      content: q,
      createdAt: new Date().toISOString(),
      sources: []
    };
    this.messages.update(m => [...m, tempUser]);
    this.shouldScroll = true;

    this.chatService.sendMessage({
      conversationId: this.activeConversationId() ?? undefined,
      question: q
    }).subscribe({
      next: res => {
        this.activeConversationId.set(res.conversationId);
        this.messages.update(m => [...m, res.message]);
        this.sourcesChanged.emit(res.message.sources);
        this.sending.set(false);
        this.shouldScroll = true;
        this.loadConversations();
      },
      error: () => {
        this.messages.update(m => m.filter(msg => msg.id !== tempUser.id));
        this.sending.set(false);
        this.question.set(q);
      }
    });
  }

  deleteConversation(id: string, e: Event) {
    e.stopPropagation();
    if (!confirm('Delete this conversation?')) return;
    this.chatService.deleteConversation(id).subscribe({
      next: () => {
        this.conversations.update(c => c.filter(cv => cv.id !== id));
        if (this.activeConversationId() === id) this.newConversation();
      }
    });
  }

  onKeydown(e: KeyboardEvent) {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault();
      this.send();
    }
  }

  activeConversationTitle(): string {
    const conv = this.conversations().find(c => c.id === this.activeConversationId());
    return conv?.title ?? 'New Conversation';
  }

  private scrollToBottom() {
    try {
      this.messagesEnd?.nativeElement?.scrollIntoView({ behavior: 'smooth' });
    } catch {}
  }

  formatTime(iso: string): string {
    return new Date(iso).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
  }
}
