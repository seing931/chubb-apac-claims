import { bootstrapApplication } from '@angular/platform-browser';
import { AppComponent } from './app/app.component';
import { appConfig } from './app/app.config';
import { environment } from './environments/environment';

async function prepareMocks(): Promise<void> {
  if (typeof window === 'undefined' || !environment.useMocks) {
    return;
  }
  const { worker } = await import('./mocks/browser');
  await worker.start({
    onUnhandledRequest: 'bypass',
  });
}

prepareMocks().then(() =>
  bootstrapApplication(AppComponent, appConfig).catch((err) => console.error(err))
);