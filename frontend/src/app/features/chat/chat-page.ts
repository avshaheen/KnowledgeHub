import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { ConversationsApi } from '../../core/api/conversations-api';
import { DocumentsApi } from '../../core/api/documents-api';
import { AuthService } from '../../core/auth/auth.service';
import { ChatMessage, Citation, Conversation } from '../../core/models';
import { formatRelative } from '../../shared/format';
import { MessageContent } from './message-content';

/** Ask questions about the company documents you may see. The open chat's id is in the URL: /chat?c=<id> */
@Component({
  selector: 'app-chat-page',
  imports: [RouterLink, MessageContent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './chat-page.html',
  styleUrl: './chat-page.css',
})
export class ChatPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(ConversationsApi);
  private readonly documentsApi = inject(DocumentsApi);
  protected readonly auth = inject(AuthService);

  private readonly scroller = viewChild<ElementRef<HTMLElement>>('scroller');

  protected readonly conversations = signal<Conversation[]>([]);
  protected readonly activeId = signal<string | null>(null);
  protected readonly messages = signal<ChatMessage[]>([]);
  protected readonly draft = signal('');
  protected readonly sending = signal(false);

  protected readonly canSend = computed(() => this.draft().trim().length > 0 && !this.sending());
  protected readonly activeTitle = computed(
    () => this.conversations().find((c) => c.id === this.activeId())?.title ?? 'New chat',
  );

  protected readonly examples = [
    'How many days of annual leave do I get?',
    'Can I work from home on Wednesday?',
    'What is the hotel limit when travelling in Europe?',
    'What should I do if I lose my laptop?',
    'What is the salary range for a senior engineer?',
    'When do we deploy to production?',
  ];
  protected readonly formatRelative = formatRelative;

  constructor() {
    this.api.list().subscribe((list) => this.conversations.set(list));

    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      const id = params.get('c');
      if (id === this.activeId()) {
        return;
      }
      this.activeId.set(id);
      this.messages.set([]);
      if (id) {
        this.api.get(id).subscribe({
          next: (conversation) => {
            this.messages.set(conversation.messages);
            this.scrollToBottom();
          },
          error: () => void this.router.navigate(['/chat']),
        });
      }
    });
  }

  protected newChat(): void {
    void this.router.navigate(['/chat']);
  }

  protected remove(conversation: Conversation): void {
    if (!confirm(`Delete "${conversation.title}"?`)) {
      return;
    }
    this.api.delete(conversation.id).subscribe(() => {
      this.conversations.update((list) => list.filter((c) => c.id !== conversation.id));
      if (this.activeId() === conversation.id) {
        this.newChat();
      }
    });
  }

  protected openCitation(citation: Citation): void {
    this.documentsApi.open(citation.documentId, citation.pageNumber);
  }

  protected useExample(text: string): void {
    this.draft.set(text);
    void this.send();
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
      event.preventDefault();
      void this.send();
    }
  }

  protected async send(): Promise<void> {
    const question = this.draft().trim();
    if (!question || this.sending()) {
      return;
    }
    this.sending.set(true);
    this.draft.set('');

    const temporary: ChatMessage = { id: 'temp', role: 'User', content: question, citations: [], createdAt: new Date().toISOString() };

    try {
      // 1. First question in a new chat? Create the conversation.
      let id = this.activeId();
      if (!id) {
        const created = await firstValueFrom(this.api.create());
        id = created.id;
        this.activeId.set(id);
        this.conversations.update((list) => [created, ...list]);
        void this.router.navigate([], { relativeTo: this.route, queryParams: { c: id } });
      }

      // 2. Show the question straight away, then wait for the answer.
      this.messages.update((list) => [...list, temporary]);
      this.scrollToBottom();
      const result = await firstValueFrom(this.api.ask(id, question));

      // 3. Replace the temporary message with the saved ones.
      this.messages.update((list) => [...list.filter((m) => m.id !== 'temp'), result.userMessage, result.assistantMessage]);
      const now = new Date().toISOString();
      this.conversations.update((list) => {
        const current = list.find((c) => c.id === id);
        return current ? [{ ...current, title: result.conversationTitle, updatedAt: now }, ...list.filter((c) => c.id !== id)] : list;
      });
      this.scrollToBottom();
    } catch {
      // The error toast is shown by the HTTP interceptor. Give the question back.
      this.messages.update((list) => list.filter((m) => m.id !== 'temp'));
      this.draft.set(question);
    } finally {
      this.sending.set(false);
    }
  }

  private scrollToBottom(): void {
    const element = this.scroller()?.nativeElement;
    if (element) {
      requestAnimationFrame(() => (element.scrollTop = element.scrollHeight));
    }
  }
}
