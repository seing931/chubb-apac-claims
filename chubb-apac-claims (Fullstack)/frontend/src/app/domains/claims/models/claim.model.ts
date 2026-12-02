import { ApacMarket } from '../../../core/auth/auth.store';

export type ClaimLine = 'MOTOR' | 'PROPERTY';
export type ClaimStatus =
  | 'SUBMITTED'
  | 'TRIAGE'
  | 'RFI_PENDING'
  | 'UNDER_ASSESSMENT'
  | 'SETTLED'
  | 'REJECTED';

export interface RfiRequest {
  rfiId: string;
  requestedAt: string;
  prompt: string;
  responseNote?: string;
  fulfilledAt?: string;
}

export interface Claim {
  id: string;
  policyNumber: string;
  claimantName: string;
  market: ApacMarket;
  line: ClaimLine;
  status: ClaimStatus;
  incidentDate: string;
  location: string;
  description: string;
  estimatedAmountLocal: number;
  assigneeId?: string;
  slaDueAt: string;
  fraudScore: number; // 0-100, populated asynchronously by triage worker
  openRfi?: RfiRequest;
  updatedAt: string;
}

export type KafkaTopic =
  | 'claims.fnol.submitted'
  | 'claims.triage.scored'
  | 'claims.rfi.requested'
  | 'claims.rfi.fulfilled'
  | 'claims.decision.issued';

export interface KafkaEvent<TPayload = Record<string, unknown>> {
  eventId: string;
  topic: KafkaTopic;
  partitionKey: string; // claimId
  market: ApacMarket;
  timestamp: string;
  payload: TPayload;
}