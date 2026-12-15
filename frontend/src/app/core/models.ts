// The shapes of the JSON the API sends back (they match the ...VM classes in C#).

export type UserRole = 'Employee' | 'Admin';

export interface User {
  id: string;
  email: string;
  fullName: string;
  role: UserRole;
  department: string;
}

/** Returned by POST /api/auth/login */
export interface LoginResult {
  token: string;
  expiresAt: string;
  user: User;
}

export type DocumentStatus = 'Pending' | 'Processing' | 'Ready' | 'Failed';

export interface CompanyDocument {
  id: string;
  fileName: string;
  fileType: string;
  sizeBytes: number;
  /** "Everyone" or a department */
  department: string;
  status: DocumentStatus;
  chunkCount: number;
  error: string | null;
  uploadedBy: string;
  createdAt: string;
  processedAt: string | null;
}

export interface Citation {
  number: number;
  documentId: string;
  fileName: string;
  /** Only for PDFs */
  pageNumber: number | null;
  snippet: string;
}

export type MessageRole = 'User' | 'Assistant';

export interface ChatMessage {
  id: string;
  role: MessageRole;
  content: string;
  citations: Citation[];
  createdAt: string;
}

export interface Conversation {
  id: string;
  title: string;
  createdAt: string;
  updatedAt: string;
}

export interface ConversationDetail extends Conversation {
  messages: ChatMessage[];
}

/** Returned by POST /api/conversations/{id}/messages */
export interface AskQuestionResult {
  userMessage: ChatMessage;
  assistantMessage: ChatMessage;
  conversationTitle: string;
}

/** RFC 9457 problem details returned by the API. */
export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}
