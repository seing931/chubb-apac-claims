import { Routes } from '@angular/router';
import { canMatchClaimant, canMatchStaff } from './core/auth/role.guard';

export const APP_ROUTES: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'claims' },
  {
    path: 'claims',
    canMatch: [canMatchClaimant],
    loadChildren: () => import('./features/claimant-portal/claimant.routes').then((m) => m.CLAIMANT_ROUTES),
  },
  {
    path: 'workbench',
    canMatch: [canMatchStaff],
    loadChildren: () => import('./features/staff-workbench/staff.routes').then((m) => m.STAFF_ROUTES),
  },
  { path: '**', redirectTo: 'claims' },
];