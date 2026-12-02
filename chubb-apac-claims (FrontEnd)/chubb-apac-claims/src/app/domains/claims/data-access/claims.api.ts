import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { Claim } from '../models/claim.model';
import { FnolDraft } from './claims.store';

@Injectable({ providedIn: 'root' })
export class ClaimsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/claims';

  listClaims(): Observable<Claim[]> {
    return this.http.get<{ data: Claim[] }>(this.baseUrl).pipe(map((res) => res.data));
  }

  submitFnol(draft: FnolDraft): Observable<Claim> {
    return this.http.post<Claim>(this.baseUrl, draft);
  }

  assignClaim(claimId: string, adjusterId: string): Observable<Claim> {
    return this.http.post<Claim>(`${this.baseUrl}/${claimId}/assign`, { adjusterId });
  }

  issueRfi(claimId: string, prompt: string): Observable<Claim> {
    return this.http.post<Claim>(`${this.baseUrl}/${claimId}/rfi`, { prompt });
  }

  fulfillRfi(claimId: string, responseNote: string): Observable<Claim> {
    return this.http.post<Claim>(`${this.baseUrl}/${claimId}/rfi/fulfill`, { responseNote });
  }

  decideClaim(
    claimId: string,
    decision: 'SETTLED' | 'REJECTED',
    approvedAmountLocal?: number
  ): Observable<Claim> {
    return this.http.patch<Claim>(`${this.baseUrl}/${claimId}/decision`, {
      decision,
      approvedAmountLocal,
    });
  }
}