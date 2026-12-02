// src/app/core/layout/kafka-inspector.component.ts
import { Component, inject, signal, computed, ChangeDetectionStrategy } from '@angular/core';
import { DatePipe, JsonPipe } from '@angular/common';
import { ClaimsStore } from '../../domains/claims/data-access/claims.store';
import { KafkaTopic } from '../../domains/claims/models/claim.model';

@Component({
  selector: 'app-kafka-inspector',
  imports: [DatePipe, JsonPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
   .live-dot {
      position: relative;
      display: inline-flex;
      width: 10px;
      height: 10px;
    }

    .live-dot::before {
      content: "";
      position: absolute;
      inset: 0;
      border-radius: 50%;
      background: var(--accent-teal);
      opacity: 0.45;
      animation: pulse-ring 1.6s cubic-bezier(0.4, 0, 0.6, 1) infinite;
    }

    .live-dot::after {
      content: "";
      position: relative;
      width: 10px;
      height: 10px;
      border-radius: 50%;
      background: var(--accent-teal);
    }

    @keyframes pulse-ring {
      0% { transform: scale(1); opacity: 0.5; }
      75%, 100% { transform: scale(2); opacity: 0; }
    }

    .inspector-body {
      margin-top: 14px;
      max-height: 340px;
      overflow-y: auto;
      display: flex;
      flex-direction: column;
      gap: 10px;
    }

    .event-card {
      border: 1px solid var(--border-color);
      border-left: 3px solid var(--accent-teal);
      border-radius: var(--radius-md);
      padding: 12px 14px;
      background: var(--bg-surface);
    }

    .event-top {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 10px;
      flex-wrap: wrap;
    }

    .event-tags {
      display: flex;
      align-items: center;
      gap: 6px;
      flex-wrap: wrap;
    }

    .topic-badge {
      font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
      font-size: 0.75rem;
      font-weight: 700;
      padding: 2px 8px;
      border-radius: var(--radius-sm);
      border: 1px solid transparent;
    }

    .topic--submitted { background: #eff6ff; color: #1d4ed8; border-color: #bfdbfe; }
    .topic--scored    { background: #f5f3ff; color: #6d28d9; border-color: #ddd6fe; }
    .topic--rfi-req   { background: #fffbeb; color: #b45309; border-color: #fde68a; }
    .topic--rfi-ful   { background: #ecfeff; color: #0e7490; border-color: #a5f3fc; }
    .topic--decision  { background: #ecfdf5; color: #047857; border-color: #a7f3d0; }

    .meta-pill {
      font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
      font-size: 0.72rem;
      font-weight: 600;
      padding: 2px 8px;
      border-radius: var(--radius-sm);
      background: var(--bg-subtle);
      border: 1px solid var(--border-color);
      color: var(--text-secondary);
    }

    .event-timestamp {
      font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
      font-size: 0.75rem;
      color: var(--text-muted);
    }

    .event-payload {
      margin: 8px 0 0;
      padding: 10px 12px;
      background: #0f172a;
      color: #e2e8f0;
      border-radius: var(--radius-sm);
      font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
      font-size: 0.75rem;
      line-height: 1.5;
      overflow-x: auto;
    }
  `,
  template: `
    <aside class="inspector-card">
      <!-- Header Bar -->
      <div class="inspector-header">
        <div class="inspector-title-group">
          <span class="live-dot" aria-hidden="true"></span>
          <h3 class="inspector-title">Kafka Event Stream Inspector</h3>
          <span class="inspector-count">
            {{ visibleEvents().length }} {{ visibleEvents().length === 1 ? 'event' : 'events' }}
          </span>
        </div>

        <div class="inspector-toolbar">
          <select
            aria-label="Filter Kafka topic"
            class="topic-select"
            [value]="selectedTopic()"
            (change)="selectedTopic.set($any($event.target).value)"
          >
            <option value="ALL">All Topics (claims.*)</option>
            @for (topic of topics; track topic) {
              <option [value]="topic">{{ topic }}</option>
            }
          </select>

          <button
            type="button"
            class="inspector-btn inspector-btn--clear"
            (click)="store.clearEvents()"
          >
            Clear
          </button>

          <button
            type="button"
            class="inspector-btn inspector-btn--toggle"
            (click)="expanded.set(!expanded())"
          >
            {{ expanded() ? 'Collapse' : 'Expand' }}
          </button>
        </div>
      </div>

      <!-- Event Stream Body -->
      @if (expanded()) {
        <div class="inspector-body">
          @if (visibleEvents().length === 0) {
            <p class="inspector-empty">
              No Kafka events captured yet. Submit an FNOL claim, issue an RFI, or settle a claim to observe async event flow.
            </p>
          } @else {
            @for (evt of visibleEvents(); track evt.eventId) {
              <div class="event-card">
                <div class="event-top">
                  <div class="event-tags">
                    <span [class]="topicBadgeClass(evt.topic)">
                      {{ evt.topic }}
                    </span>
                    <span class="meta-pill">key: {{ evt.partitionKey }}</span>
                    <span class="meta-pill">market: {{ evt.market }}</span>
                  </div>
                  <span class="event-timestamp">
                    {{ evt.eventId }} · {{ evt.timestamp | date: 'HH:mm:ss.SSS' }}
                  </span>
                </div>

                <pre class="event-payload">{{ evt.payload | json }}</pre>
              </div>
            }
          }
        </div>
      }
    </aside>
  `,
})
export class KafkaInspectorComponent {
  readonly store = inject(ClaimsStore);
  readonly expanded = signal<boolean>(true);
  readonly selectedTopic = signal<KafkaTopic | 'ALL'>('ALL');

  readonly topics: KafkaTopic[] = [
    'claims.fnol.submitted',
    'claims.triage.scored',
    'claims.rfi.requested',
    'claims.rfi.fulfilled',
    'claims.decision.issued',
  ];

  readonly visibleEvents = computed(() => {
    const topic = this.selectedTopic();
    return this.store
      .recentEvents()
      .filter((e) => (topic === 'ALL' ? true : e.topic === topic));
  });

topicBadgeClass(topic: string): string {
  const base = 'topic-badge ';
  switch (topic) {
    case 'claims.fnol.submitted':
      return base + 'topic--submitted';
    case 'claims.triage.scored':
      return base + 'topic--scored';
    case 'claims.rfi.requested':
      return base + 'topic--rfi-req';
    case 'claims.rfi.fulfilled':
      return base + 'topic--rfi-ful';
    case 'claims.decision.issued':
      return base + 'topic--decision';
    default:
      return base + 'topic--submitted';
  }
}

}