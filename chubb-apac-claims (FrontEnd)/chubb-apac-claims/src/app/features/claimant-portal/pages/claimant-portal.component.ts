// src/app/features/claimant-portal/pages/claimant-portal.component.ts
import { Component, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ClaimsStore } from '../../../domains/claims/data-access/claims.store';
import { APAC_MARKETS, ApacMarket, AuthStore } from '../../../core/auth/auth.store';
import { ClaimLine } from '../../../domains/claims/models/claim.model';

@Component({
  selector: 'app-claimant-portal',
  imports: [CurrencyPipe, DatePipe, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './claimant-portal.component.css',
  template: `
    <section class="portal-stack">
      @if (store.claimantActionRequired().length > 0) {
        <div class="alert-card">
          @for (claim of store.claimantActionRequired(); track claim.id) {
            <div class="alert-row">
              <div class="alert-copy">
                <h2 class="alert-title">
                  <span class="alert-icon">▲</span>
                  Action Required
                </h2>
                <p class="alert-desc">
                  <strong>{{ claim.id }}</strong> · {{ claim.openRfi?.prompt }}
                </p>
              </div>

              <div class="alert-actions">
                <div class="rfi-input-wrap">
                  <span class="rfi-sublabel">Document / statement reference</span>
                  <div class="file-input-group">
                    <input
                      type="text"
                      class="rfi-input"
                      placeholder="Provide document reference or statement..."
                      [ngModel]="rfiInputs()[claim.id] ?? ''"
                      (ngModelChange)="updateRfiInput(claim.id, $event)"
                    />
                  </div>
                </div>
                <button
                  type="button"
                  class="btn-primary-teal"
                  (click)="submitRfi(claim.id)"
                >
                  Submit Info
                </button>
              </div>
            </div>
          }
        </div>
      }

      <!-- Report New Incident (FNOL) -->
      <form class="card" (ngSubmit)="createClaim()">
        <h2 class="section-heading">Report an Incident (FNOL)</h2>

        <div class="fnol-grid">
          <div class="field">
            <label for="market">APAC Market</label>
            <select id="market" [(ngModel)]="market" name="market">
              @for (code of marketCodes; track code) {
                <option [value]="code">
                  {{ code }} — {{ markets[code].country }} ({{ markets[code].currency }})
                </option>
              }
            </select>
          </div>

          <div class="field">
            <label for="line">Cover Line</label>
            <select id="line" [(ngModel)]="line" name="line">
              <option value="MOTOR">Motor</option>
              <option value="PROPERTY">Property</option>
            </select>
          </div>

          <div class="field">
            <label for="location">Incident Location</label>
            <input
              id="location"
              type="text"
              required
              [(ngModel)]="location"
              name="location"
              placeholder="e.g., Orchard Road, Singapore"
            />
          </div>

          <div class="field">
            <label for="estimatedAmountLocal">Estimated Loss ({{ markets[market].currency }})</label>
            <input
              id="estimatedAmountLocal"
              type="number"
              min="1"
              required
              [(ngModel)]="estimatedAmountLocal"
              name="estimatedAmountLocal"
            />
          </div>

          <div class="field">
            <label for="description">What Happened?</label>
            <input
              id="description"
              type="text"
              required
              [(ngModel)]="description"
              name="description"
              placeholder="Describe the incident clearly..."
            />
          </div>

          <button type="submit" class="btn-submit-dark">Submit Claim</button>
        </div>
      </form>

      <!-- Claimant Live Claim Tracker -->
      <section class="claims-section">
        <h2 class="section-heading">Your Claims ({{ store.claimantClaims().length }})</h2>

        <div class="claims-list">
          @for (claim of store.claimantClaims(); track claim.id) {
            <article class="claim-item">
              <div class="claim-header">
                <span class="claim-code">{{ claim.id }} · {{ claim.market }} · {{ claim.line }}</span>
                <span class="status-badge">{{ claim.status }}</span>
              </div>
              <p class="claim-summary">{{ claim.description }}</p>
              <div class="claim-meta">
                <span>Location: {{ claim.location }}</span>
                <span>
                  Est. Loss:
                  <strong>{{ claim.estimatedAmountLocal | currency: markets[claim.market].currency }}</strong>
                </span>
                <span>Updated: {{ claim.updatedAt | date: 'short' }}</span>
              </div>
            </article>
          }
        </div>
      </section>
    </section>
  `,
})
export class ClaimantPortalComponent {
  readonly store = inject(ClaimsStore);
  private readonly auth = inject(AuthStore);

  readonly markets = APAC_MARKETS;
  readonly marketCodes = Object.keys(APAC_MARKETS) as ApacMarket[];

  market: ApacMarket = this.auth.activeMarket();
  line: ClaimLine = 'MOTOR';
  location = '';
  estimatedAmountLocal = 5000;
  description = '';

  private readonly _rfiInputs = signal<Record<string, string>>({});
  readonly rfiInputs = this._rfiInputs.asReadonly();

  updateRfiInput(claimId: string, val: string): void {
    this._rfiInputs.update((m) => ({ ...m, [claimId]: val }));
  }

  submitRfi(claimId: string): void {
    const note = (this._rfiInputs()[claimId] ?? '').trim();
    if (!note) return;
    this.store.fulfillRfi(claimId, note);
    this._rfiInputs.update((m) => ({ ...m, [claimId]: '' }));
  }

  createClaim(): void {
    if (!this.location.trim() || !this.description.trim()) return;
    this.store.submitFnol({
      policyNumber: this.auth.currentUserId(),
      claimantName: 'Aiman Hakim',
      market: this.market,
      line: this.line,
      incidentDate: new Date().toISOString().slice(0, 10),
      location: this.location.trim(),
      description: this.description.trim(),
      estimatedAmountLocal: this.estimatedAmountLocal,
    });
    this.location = '';
    this.description = '';
  }
}