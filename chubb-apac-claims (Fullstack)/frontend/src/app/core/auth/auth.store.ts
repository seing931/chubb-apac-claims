// src/app/core/auth/auth.store.ts
import { Injectable, signal, computed } from '@angular/core';

export type UserPersona = 'CLAIMANT' | 'STAFF';
export type ApacMarket = 'SG' | 'HK' | 'MY' | 'TH' | 'AU' | 'JP';

export interface MarketConfig {
  code: ApacMarket;
  country: string;
  currency: 'SGD' | 'HKD' | 'MYR' | 'THB' | 'AUD' | 'JPY';
  usdRate: number; // Amount in local currency per 1 USD
  slaHours: number;
}

export const APAC_MARKETS: Record<ApacMarket, MarketConfig> = {
  SG: { code: 'SG', country: 'Singapore', currency: 'SGD', usdRate: 1.34, slaHours: 48 },
  HK: { code: 'HK', country: 'Hong Kong', currency: 'HKD', usdRate: 7.78, slaHours: 48 },
  MY: { code: 'MY', country: 'Malaysia', currency: 'MYR', usdRate: 4.42, slaHours: 72 },
  TH: { code: 'TH', country: 'Thailand', currency: 'THB', usdRate: 35.8, slaHours: 72 },
  AU: { code: 'AU', country: 'Australia', currency: 'AUD', usdRate: 1.53, slaHours: 48 },
  JP: { code: 'JP', country: 'Japan', currency: 'JPY', usdRate: 152.0, slaHours: 48 },
};

@Injectable({ providedIn: 'root' })
export class AuthStore {
  readonly persona = signal<UserPersona>('CLAIMANT');
  readonly activeMarket = signal<ApacMarket>('MY');
  readonly currentUserId = signal<string>('POL-MY-88412');

  readonly marketConfig = computed(() => APAC_MARKETS[this.activeMarket()]);
  readonly isStaff = computed(() => this.persona() === 'STAFF');

  switchPersona(next: UserPersona): void {
    this.persona.set(next);
    this.currentUserId.set(next === 'CLAIMANT' ? 'POL-MY-88412' : 'ADJ-SG-204');
  }

  setMarket(market: ApacMarket): void {
    this.activeMarket.set(market);
  }
}