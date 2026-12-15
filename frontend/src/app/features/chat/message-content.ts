import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { Citation } from '../../core/models';

interface Segment {
  text: string;
  citation?: Citation;
}

/** Shows an answer, with every "[1]" turned into a small button that opens the cited document. */
@Component({
  selector: 'app-message-content',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Kept on few lines on purpose: whitespace matters because the host uses pre-wrap.
  template: `@for (segment of segments(); track $index) {@if (segment.citation; as c) {<button type="button" class="cite" [title]="c.fileName" (click)="openCitation.emit(c)">{{ c.number }}</button>} @else {<span>{{ segment.text }}</span>}}`,
  styles: `
    :host {
      white-space: pre-wrap;
      overflow-wrap: anywhere;
    }
    .cite {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-width: 1.2rem;
      height: 1.2rem;
      padding: 0 0.25rem;
      margin: 0 0.1rem;
      border: none;
      border-radius: 6px;
      background: var(--primary-soft);
      color: var(--primary);
      font: inherit;
      font-size: 0.72rem;
      font-weight: 700;
      vertical-align: 0.1em;
      cursor: pointer;
    }
  `,
})
export class MessageContent {
  readonly content = input.required<string>();
  readonly citations = input<Citation[]>([]);
  readonly openCitation = output<Citation>();

  protected readonly segments = computed(() => {
    const byNumber = new Map(this.citations().map((c) => [c.number, c]));
    const content = this.content();
    const segments: Segment[] = [];
    let last = 0;

    for (const match of content.matchAll(/\[(\d{1,2})\]/g)) {
      const citation = byNumber.get(Number(match[1]));
      if (!citation) {
        continue;
      }
      const index = match.index ?? 0;
      if (index > last) {
        segments.push({ text: content.slice(last, index) });
      }
      segments.push({ text: match[0], citation });
      last = index + match[0].length;
    }

    if (last < content.length) {
      segments.push({ text: content.slice(last) });
    }
    return segments;
  });
}
