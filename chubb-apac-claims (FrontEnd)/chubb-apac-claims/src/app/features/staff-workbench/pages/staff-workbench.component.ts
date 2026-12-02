// src/app/features/staff-workbench/pages/staff-workbench.component.ts
import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { ClaimsStore } from '../../../domains/claims/data-access/claims.store';
import { APAC_MARKETS, ApacMarket, AuthStore } from '../../../core/auth/auth.store';
import { ClaimStatus } from '../../../domains/claims/models/claim.model';

@Component({
  selector: 'app-staff-workbench',
  imports: [CurrencyPipe, DatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './staff-workbench.component.css',
  template: `
    <section class="workbench-stack">
      <!-- Manager & Ops Liability Exposure Summary -->
      <div class="kpi-grid">
        <div class="kpi-card">
          <span class="kpi-label">Total Open Exposure (USD Equiv.)</span>
          <span class="kpi-value">
            {{ store.totalOpenExposureUsd() | currency: 'USD' : 'symbol' : '1.0-0' }}
          </span>
        </div>

        <div class="kpi-card">
          <span class="kpi-label">Queue Volume (Filtered)</span>
          <span class="kpi-value">{{ store.filteredStaffClaims().length }}</span>
        </div>

        <div class="kpi-card">
          <span class="kpi-label">Recent Kafka Events</span>
          <span class="kpi-value kpi-value--accent">{{ store.recentEvents().length }}</span>
        </div>
      </div>

      <!-- Claims Queue & Triage Actions -->
      <div class="workbench-card">
        <div class="toolbar-row">
          <div class="filter-group">
            <label class="filter-field">
              Market
              <select
                [value]="store.marketFilter()"
                (change)="store.setMarketFilter($any($event.target).value)"
              >
                <option value="ALL">All 6 APAC Markets</option>
                @for (code of marketCodes; track code) {
                  <option [value]="code">{{ code }} — {{ markets[code].country }}</option>
                }
              </select>
            </label>

            <label class="filter-field">
              Status
              <select
                [value]="store.statusFilter()"
                (change)="store.setStatusFilter($any($event.target).value)"
              >
                @for (st of statuses; track st) {
                  <option [value]="st">{{ st }}</option>
                }
              </select>
            </label>
          </div>
        </div>

        <div class="queue-list">
          @for (claim of store.filteredStaffClaims(); track claim.id) {
            <article class="queue-item">
              <div class="queue-top">
                <div class="claim-identity">
                  <span class="claim-id">{{ claim.id }}</span>
                  <span>{{ claim.market }} · {{ claim.line }}</span>
                  <span class="fraud-pill">Fraud Score: {{ claim.fraudScore }}/100</span>
                </div>

                <span class="sla-text">
                  SLA Due: <strong>{{ claim.slaDueAt | date: 'short' }}</strong>
                </span>
              </div>

              <p class="queue-desc">{{ claim.description }}</p>

              <div class="queue-meta-bar">
                <div class="queue-meta">
                  <span>
                    Reserve:
                    <strong>{{ claim.estimatedAmountLocal | currency: markets[claim.market].currency }}</strong>
                  </span>
                  <span>
                    Status: <span class="status-badge">{{ claim.status }}</span>
                  </span>
                  <span>
                    Assignee: <strong>{{ claim.assigneeId ?? 'Unassigned' }}</strong>
                  </span>
                </div>

                <div class="action-group">
                  <button
                    type="button"
                    class="btn-action btn-pickup"
                    (click)="store.assignToMe(claim.id, auth.currentUserId())"
                  >
                    Pick Up
                  </button>
                  <button
                    type="button"
                    class="btn-action btn-rfi"
                    (click)="
                      store.issueRfi(
                        claim.id,
                        'Please provide itemized repair estimate and incident photos.'
                      )
                    "
                  >
                    Request Info (RFI)
                  </button>
                  <button
                    type="button"
                    class="btn-action btn-settle"
                    (click)="store.decideClaim(claim.id, 'SETTLED')"
                  >
                    Settle
                  </button>
                  <button
                    type="button"
                    class="btn-action btn-reject"
                    (click)="store.decideClaim(claim.id, 'REJECTED')"
                  >
                    Reject
                  </button>
                </div>
              </div>
            </article>
          }
        </div>
      </div>
    </section>
  `,
})
export class StaffWorkbenchComponent {
  readonly store = inject(ClaimsStore);
  readonly auth = inject(AuthStore);
  readonly markets = APAC_MARKETS;
  readonly marketCodes = Object.keys(APAC_MARKETS) as ApacMarket[];
  readonly statuses: Array<ClaimStatus | 'ALL'> = [
    'ALL',
    'SUBMITTED',
    'TRIAGE',
    'RFI_PENDING',
    'UNDER_ASSESSMENT',
    'SETTLED',
    'REJECTED',
  ];
}