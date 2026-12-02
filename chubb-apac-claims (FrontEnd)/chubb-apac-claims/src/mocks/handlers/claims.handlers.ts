import { http, HttpResponse, delay } from 'msw';
import { Claim, KafkaEvent } from '../../app/domains/claims/models/claim.model';
import { APAC_MARKETS, ApacMarket } from '../../app/core/auth/auth.store';
import { FnolDraft } from '../../app/domains/claims/data-access/claims.store';

// In-memory mock database initialized with seed claims
let claimsDb: Claim[] = [
  {
    id: 'CLM-MY-90411',
    policyNumber: 'POL-MY-88412',
    claimantName: 'Aiman Hakim',
    market: 'MY',
    line: 'MOTOR',
    status: 'RFI_PENDING',
    incidentDate: '2026-11-26',
    location: 'Damansara-Puchong Expressway (LDP), Selangor',
    description: 'Rear-end collision during heavy monsoon rain; bumper and tail-light assembly damaged.',
    estimatedAmountLocal: 8400,
    assigneeId: 'ADJ-SG-204',
    slaDueAt: '2026-12-01T10:00:00Z',
    fraudScore: 14,
    openRfi: {
      id: 'RFI-3019',
      requestedAt: '2026-11-28T09:15:00Z',
      prompt: 'Please upload a clear photo of the police report receipt and dashcam clip around impact.',
    },
    updatedAt: '2026-11-28T09:15:00Z',
  },
  {
    id: 'CLM-SG-77102',
    policyNumber: 'POL-SG-51093',
    claimantName: 'Mei Ling Tan',
    market: 'SG',
    line: 'PROPERTY',
    status: 'UNDER_ASSESSMENT',
    incidentDate: '2026-11-25',
    location: 'Tanjong Pagar Commercial Unit',
    description: 'Burst ceiling riser pipe caused water ingress across false ceiling and server rack.',
    estimatedAmountLocal: 42500,
    assigneeId: 'ADJ-SG-204',
    slaDueAt: '2026-11-30T23:00:00Z',
    fraudScore: 19,
    updatedAt: '2026-11-29T14:20:00Z',
  },
  {
    id: 'CLM-AU-33890',
    policyNumber: 'POL-AU-19044',
    claimantName: 'Liam O’Connor',
    market: 'AU',
    line: 'PROPERTY',
    status: 'TRIAGE',
    incidentDate: '2026-11-29',
    location: 'Brisbane Southside, QLD',
    description: 'Severe hailstorm cracked solar panels and tiled roof section.',
    estimatedAmountLocal: 19800,
    slaDueAt: '2026-12-01T06:00:00Z',
    fraudScore: 22,
    updatedAt: '2026-11-30T08:45:00Z',
  },
  {
    id: 'CLM-JP-55219',
    policyNumber: 'POL-JP-77210',
    claimantName: 'Kenji Takahashi',
    market: 'JP',
    line: 'MOTOR',
    status: 'SUBMITTED',
    incidentDate: '2026-11-30',
    location: 'Minato-ku, Tokyo',
    description: 'Side-swipe incident at intersection; left doors dented, airbag undeployed.',
    estimatedAmountLocal: 680000,
    slaDueAt: '2026-12-02T03:00:00Z',
    fraudScore: 11,
    updatedAt: '2026-11-30T06:10:00Z',
  },
];

// Broadcasts simulated Kafka events over BroadcastChannel so Angular's KafkaEventBusService receives them
const kafkaChannel = new BroadcastChannel('chubb-apac-kafka-bus');

function publishMockKafkaEvent(
  topic: KafkaEvent['topic'],
  claim: Claim,
  payload: Record<string, unknown>
): void {
  const evt: KafkaEvent = {
    eventId: `evt_${crypto.randomUUID().slice(0, 8)}`,
    topic,
    partitionKey: claim.id,
    market: claim.market,
    timestamp: new Date().toISOString(),
    payload,
  };
  kafkaChannel.postMessage(evt);
}

export const claimsHandlers = [
  // GET /api/v1/claims?market=SG
  http.get('/api/v1/claims', async ({ request }) => {
    await delay(180);
    const url = new URL(request.url);
    const market = url.searchParams.get('market') as ApacMarket | null;
    const data = market ? claimsDb.filter((c) => c.market === market) : claimsDb;
    return HttpResponse.json({ data, total: data.length });
  }),

  // POST /api/v1/claims (FNOL Submission + Async Triage Worker)
  http.post('/api/v1/claims', async ({ request }) => {
    await delay(250);
    const draft = (await request.json()) as FnolDraft;
    const now = new Date();
    const claimId = `CLM-${draft.market}-${Math.floor(10000 + Math.random() * 90000)}`;
    const slaHours = APAC_MARKETS[draft.market].slaHours;

    const created: Claim = {
      id: claimId,
      policyNumber: draft.policyNumber,
      claimantName: draft.claimantName,
      market: draft.market,
      line: draft.line,
      status: 'SUBMITTED',
      incidentDate: draft.incidentDate,
      location: draft.location,
      description: draft.description,
      estimatedAmountLocal: draft.estimatedAmountLocal,
      slaDueAt: new Date(now.getTime() + slaHours * 3600_000).toISOString(),
      fraudScore: 0,
      updatedAt: now.toISOString(),
    };

    claimsDb = [created, ...claimsDb];
    publishMockKafkaEvent('claims.fnol.submitted', created, { status: 'SUBMITTED' });

    // Simulate downstream async Kafka fraud/triage consumer updating the claim after 2.5s
    setTimeout(() => {
      const fraudScore = Math.floor(8 + Math.random() * 32);
      claimsDb = claimsDb.map((c) =>
        c.id === claimId
          ? { ...c, status: 'TRIAGE', fraudScore, updatedAt: new Date().toISOString() }
          : c
      );
      const triaged = claimsDb.find((c) => c.id === claimId);
      if (triaged) {
        publishMockKafkaEvent('claims.triage.scored', triaged, {
          fraudScore,
          nextStatus: 'TRIAGE',
          claim: triaged,
        });
      }
    }, 2500);

    return HttpResponse.json(created, { status: 201 });
  }),

  // POST /api/v1/claims/:id/assign
  http.post('/api/v1/claims/:id/assign', async ({ params, request }) => {
    await delay(150);
    const { adjusterId } = (await request.json()) as { adjusterId: string };
    let updated: Claim | undefined;

    claimsDb = claimsDb.map((c) => {
      if (c.id !== params['id']) return c;
      updated = {
        ...c,
        assigneeId: adjusterId,
        status: c.status === 'SUBMITTED' || c.status === 'TRIAGE' ? 'UNDER_ASSESSMENT' : c.status,
        updatedAt: new Date().toISOString(),
      };
      return updated;
    });

    if (!updated) return HttpResponse.json({ message: 'Claim not found' }, { status: 404 });
    return HttpResponse.json(updated);
  }),

  // POST /api/v1/claims/:id/rfi (Adjuster requests info)
  http.post('/api/v1/claims/:id/rfi', async ({ params, request }) => {
    await delay(180);
    const { prompt } = (await request.json()) as { prompt: string };
    let updated: Claim | undefined;

    claimsDb = claimsDb.map((c) => {
      if (c.id !== params['id']) return c;
      updated = {
        ...c,
        status: 'RFI_PENDING',
        openRfi: {
          id: `RFI-${Math.floor(1000 + Math.random() * 9000)}`,
          requestedAt: new Date().toISOString(),
          prompt,
        },
        updatedAt: new Date().toISOString(),
      };
      return updated;
    });

    if (!updated) return HttpResponse.json({ message: 'Claim not found' }, { status: 404 });
    publishMockKafkaEvent('claims.rfi.requested', updated, { prompt });
    return HttpResponse.json(updated);
  }),

  // POST /api/v1/claims/:id/rfi/fulfill (Claimant submits requested info)
  http.post('/api/v1/claims/:id/rfi/fulfill', async ({ params, request }) => {
    await delay(180);
    const { responseNote } = (await request.json()) as { responseNote: string };
    let updated: Claim | undefined;

    claimsDb = claimsDb.map((c) => {
      if (c.id !== params['id'] || !c.openRfi) return c;
      updated = {
        ...c,
        status: 'UNDER_ASSESSMENT',
        openRfi: {
          ...c.openRfi,
          responseNote,
          fulfilledAt: new Date().toISOString(),
        },
        updatedAt: new Date().toISOString(),
      };
      return updated;
    });

    if (!updated) return HttpResponse.json({ message: 'Claim or RFI not found' }, { status: 404 });
    publishMockKafkaEvent('claims.rfi.fulfilled', updated, { nextStatus: 'UNDER_ASSESSMENT' });
    return HttpResponse.json(updated);
  }),

  // PATCH /api/v1/claims/:id/decision (Settle or Reject)
  http.patch('/api/v1/claims/:id/decision', async ({ params, request }) => {
    await delay(200);
    const { decision, approvedAmountLocal } = (await request.json()) as {
      decision: 'SETTLED' | 'REJECTED';
      approvedAmountLocal?: number;
    };
    let updated: Claim | undefined;

    claimsDb = claimsDb.map((c) => {
      if (c.id !== params['id']) return c;
      updated = {
        ...c,
        status: decision,
        estimatedAmountLocal:
          decision === 'SETTLED' && approvedAmountLocal !== undefined
            ? approvedAmountLocal
            : c.estimatedAmountLocal,
        updatedAt: new Date().toISOString(),
      };
      return updated;
    });

    if (!updated) return HttpResponse.json({ message: 'Claim not found' }, { status: 404 });
    publishMockKafkaEvent('claims.decision.issued', updated, {
      decision,
      amountLocal: updated.estimatedAmountLocal,
    });
    return HttpResponse.json(updated);
  }),
];