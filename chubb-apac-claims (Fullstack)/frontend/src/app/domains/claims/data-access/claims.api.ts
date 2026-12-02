import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Claim, KafkaEvent } from '../models/claim.model';
import { FnolDraft } from './claims.store';

@Injectable({ providedIn: 'root' })
export class ClaimsApiService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = '/api/claims';

  listClaims(): Observable<Claim[]> {
    return this.http.get<Claim[]>(this.apiUrl);
  }

  submitFnol(draft: FnolDraft): Observable<Claim> {
    return this.http.post<Claim>(this.apiUrl, draft);
  }

  assignClaim(claimId: string, assigneeId: string): Observable<Claim> {
    return this.http.patch<Claim>(`${this.apiUrl}/${claimId}/assign`, { assigneeId });
  }

  issueRfi(claimId: string, prompt: string): Observable<Claim> {
    return this.http.post<Claim>(`${this.apiUrl}/${claimId}/rfi`, { prompt });
  }

  fulfillRfi(claimId: string, response: string): Observable<Claim> {
    return this.http.post<Claim>(`${this.apiUrl}/${claimId}/rfi/fulfill`, { response });
  }

  decideClaim(
    claimId: string,
    decision: 'SETTLED' | 'REJECTED',
    approvedAmountLocal?: number
  ): Observable<Claim> {
    return this.http.post<Claim>(`${this.apiUrl}/${claimId}/decision`, {
      decision,
      approvedAmountLocal,
    });
  }

  listEvents(): Observable<KafkaEvent[]> {
    return this.http.get<KafkaEvent[]>(`${this.apiUrl}/events`);
  }

  clearEvents(): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/events`);
  }
}