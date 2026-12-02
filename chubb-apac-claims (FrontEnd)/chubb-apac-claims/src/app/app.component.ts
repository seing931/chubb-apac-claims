// src/app/app.component.ts
import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { AuthStore, UserPersona } from './core/auth/auth.store';
import { KafkaInspectorComponent } from './core/layout/kafka-inspector.component';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, KafkaInspectorComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .app-shell {
      min-height: 100vh;
      background: var(--bg-page);
      color: var(--text-primary);
    }

    .app-main-stack {
      display: flex;
      flex-direction: column;
      gap: 20px;
    }
  `,
  template: `
    <div class="app-shell">
      <header class="app-topbar">
        <span class="brand-mark">CHUBB</span>

        <div class="persona-bar">
          <span class="persona-label">User persona</span>
          <button
            type="button"
            class="persona-pill"
            [class.active]="auth.persona() === 'CLAIMANT'"
            (click)="switchRole('CLAIMANT')"
          >
            Claimant Portal
          </button>
          <button
            type="button"
            class="persona-pill"
            [class.active]="auth.persona() === 'STAFF'"
            (click)="switchRole('STAFF')"
          >
            Staff Workbench
          </button>
        </div>
      </header>

      <main class="app-container">
        <h1 class="page-title">APAC Claims Platform (SG · HK · MY · TH · AU · JP)</h1>

        <div class="app-main-stack">
          <router-outlet />
          <app-kafka-inspector />
        </div>
      </main>
    </div>
  `,
})
export class AppComponent {
  readonly auth = inject(AuthStore);
  private readonly router = inject(Router);

  switchRole(persona: UserPersona): void {
    this.auth.switchPersona(persona);
    this.router.navigateByUrl(persona === 'CLAIMANT' ? '/claims' : '/workbench');
  }
}