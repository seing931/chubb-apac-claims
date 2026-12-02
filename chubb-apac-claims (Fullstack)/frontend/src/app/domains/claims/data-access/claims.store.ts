import { Injectable, inject, signal, computed, OnDestroy, PLATFORM_ID } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Subscription } from 'rxjs';
import * as signalR from '@microsoft/signalr';
import { Claim, ClaimLine, ClaimStatus, KafkaEvent } from '../models/claim.model';
import { APAC_MARKETS, ApacMarket, AuthStore } from '../../../core/auth/auth.store';
import { ClaimsApiService } from './claims.api';

export interface FnolDraft {
  policyNumber: string;
  claimantName: string;
  market: ApacMarket;
  line: ClaimLine;
  incidentDate: string;
  location: string;
  description: string;
  estimatedAmountLocal: number;
}

@Injectable({ providedIn: 'root' })
export class ClaimsStore implements OnDestroy {
  private readonly auth = inject(AuthStore);
  private readonly api = inject(ClaimsApiService);
  private readonly platformId = inject(PLATFORM_ID);
  private readonly subs = new Subscription();

  private hubConnection?: signalR.HubConnection;

  private readonly _claims = signal<Claim[]>([]);
  private readonly _events = signal<KafkaEvent[]>([]);
  private readonly _loading = signal<boolean>(false);
  private readonly _marketFilter = signal<ApacMarket | 'ALL'>('ALL');
  private readonly _statusFilter = signal<ClaimStatus | 'ALL'>('ALL');

  readonly claims = this._claims.asReadonly();
  readonly recentEvents = this._events.asReadonly();
  readonly loading = this._loading.asReadonly();
  readonly marketFilter = this._marketFilter.asReadonly();
  readonly statusFilter = this._statusFilter.asReadonly();

  readonly claimantClaims = computed(() =>
    this._claims().filter((c) => c.policyNumber === this.auth.currentUserId())
  );

  readonly claimantActionRequired = computed(() =>
    this.claimantClaims().filter((c) => c.status === 'RFI_PENDING')
  );

  readonly filteredStaffClaims = computed(() => {
    const mkt = this._marketFilter();
    const st = this._statusFilter();
    return this._claims()
      .filter((c) => (mkt === 'ALL' ? true : c.market === mkt))
      .filter((c) => (st === 'ALL' ? true : c.status === st))
      .sort((a, b) => new Date(a.slaDueAt).getTime() - new Date(b.slaDueAt).getTime());
  });

  readonly totalOpenExposureUsd = computed(() =>
    this._claims()
      .filter((c) => c.status !== 'SETTLED' && c.status !== 'REJECTED')
      .reduce((sum, c) => sum + c.estimatedAmountLocal / APAC_MARKETS[c.market].usdRate, 0)
  );

  constructor() {
    if (isPlatformBrowser(this.platformId)) {
      this.loadInitialClaims();
      this.loadInitialEvents();
      this.startSignalRStream();
    }
  }

  loadInitialClaims(): void {
    this._loading.set(true);
    this.subs.add(
      this.api.listClaims().subscribe({
        next: (list) => {
          this._claims.set(list);
          this._loading.set(false);
        },
        error: () => this._loading.set(false),
      })
    );
  }

  loadInitialEvents(): void {
    this.subs.add(
      this.api.listEvents().subscribe({
        next: (events) => this._events.set(events),
      })
    );
  }

  private startSignalRStream(): void {
    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/claims-events')
      .withAutomaticReconnect()
      .build();

    this.hubConnection.on('KafkaEventReceived', (evt: KafkaEvent) => {
      // 1. Prepend new event to the live Event Inspector (deduped by eventId)
      this._events.update((prev) =>
        [evt, ...prev.filter((x) => x.eventId !== evt.eventId)].slice(0, 50)
      );

      // 2. Reconcile triage updates pushed from .NET
      if (evt.topic === 'claims.triage.scored') {
        const payload = evt.payload as {
          fraudScore?: number;
          nextStatus?: ClaimStatus;
          slaDueAt?: string;
        };
        this.upsertClaimPatch(evt.partitionKey, {
          ...(payload.nextStatus ? { status: payload.nextStatus } : {}),
          ...(payload.fraudScore !== undefined ? { fraudScore: payload.fraudScore } : {}),
          ...(payload.slaDueAt ? { slaDueAt: payload.slaDueAt } : {}),
          updatedAt: evt.timestamp,
        });
      }
    });

    this.hubConnection
      .start()
      .catch((err) => console.error('SignalR connection failed:', err));
  }

  setMarketFilter(market: ApacMarket | 'ALL'): void {
    this._marketFilter.set(market);
  }

  setStatusFilter(status: ClaimStatus | 'ALL'): void {
    this._statusFilter.set(status);
  }

  submitFnol(draft: FnolDraft): void {
    this.subs.add(
      this.api.submitFnol(draft).subscribe((created) => {
        this._claims.update((list) => [created, ...list]);
      })
    );
  }

  fulfillRfi(claimId: string, responseNote: string): void {
    this.subs.add(
      this.api.fulfillRfi(claimId, responseNote).subscribe((updated) => this.replaceClaim(updated))
    );
  }

  assignToMe(claimId: string, adjusterId: string): void {
    this.subs.add(
      this.api.assignClaim(claimId, adjusterId).subscribe((updated) => this.replaceClaim(updated))
    );
  }

  issueRfi(claimId: string, prompt: string): void {
    this.subs.add(
      this.api.issueRfi(claimId, prompt).subscribe((updated) => this.replaceClaim(updated))
    );
  }

  decideClaim(claimId: string, decision: 'SETTLED' | 'REJECTED', approvedAmountLocal?: number): void {
    this.subs.add(
      this.api
        .decideClaim(claimId, decision, approvedAmountLocal)
        .subscribe((updated) => this.replaceClaim(updated))
    );
  }

  clearEvents(): void {
    this.subs.add(
      this.api.clearEvents().subscribe(() => {
        this._events.set([]);
      })
    );
  }

  private replaceClaim(updated: Claim): void {
    this._claims.update((list) => list.map((c) => (c.id === updated.id ? updated : c)));
  }

  private upsertClaimPatch(claimId: string, patch: Partial<Claim>): void {
    this._claims.update((list) =>
      list.map((c) => (c.id === claimId ? { ...c, ...patch } : c))
    );
  }

  ngOnDestroy(): void {
    this.subs.unsubscribe();
    this.hubConnection?.stop();
  }
}