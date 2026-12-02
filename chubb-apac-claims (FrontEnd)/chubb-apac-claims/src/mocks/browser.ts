// src/mocks/browser.ts
import { setupWorker } from 'msw/browser';
import { claimsHandlers } from './handlers/claims.handlers';

export const worker = setupWorker(...claimsHandlers);