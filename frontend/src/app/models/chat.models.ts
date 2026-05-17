export interface Source {
  chunkId: string;
  documentName: string;
  contentExcerpt: string;
  similarityScore: number;
  pageNumber: number;
  chunkIndex: number;
}

export interface ChatMessage {
  id: string;
  role: 'user' | 'assistant';
  content: string;
  createdAt: string;
  sources: Source[];
}

export interface Conversation {
  id: string;
  title: string;
  createdAt: string;
  updatedAt: string;
  messageCount: number;
}

export interface SendMessageRequest {
  conversationId?: string;
  question: string;
}

export interface ChatResponse {
  conversationId: string;
  conversationTitle: string;
  message: ChatMessage;
}
