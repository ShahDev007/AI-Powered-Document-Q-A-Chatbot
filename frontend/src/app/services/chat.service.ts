import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import {
  ChatMessage, ChatResponse, Conversation, SendMessageRequest
} from '../models/chat.models';

@Injectable({ providedIn: 'root' })
export class ChatService {
  private readonly base = `${environment.apiUrl}/chat`;

  constructor(private http: HttpClient) {}

  sendMessage(data: SendMessageRequest) {
    return this.http.post<ChatResponse>(`${this.base}/message`, data);
  }

  getConversations() {
    return this.http.get<Conversation[]>(`${this.base}/conversations`);
  }

  getMessages(conversationId: string) {
    return this.http.get<ChatMessage[]>(`${this.base}/conversations/${conversationId}/messages`);
  }

  deleteConversation(id: string) {
    return this.http.delete(`${this.base}/conversations/${id}`);
  }
}
