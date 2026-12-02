import { Injectable, NgZone, PLATFORM_ID, inject, OnDestroy } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Subject, Observable, filter } from 'rxjs';
import { KafkaEvent, KafkaTopic } from '../../domains/claims/models/claim.model';

@Injectable({ providedIn: 'root' })
export class KafkaEventBusService implements OnDestroy {
  private readonly zone = inject(NgZone);
  private readonly platformId = inject(PLATFORM_ID);
  private readonly isBrowser = isPlatformBrowser(this.platformId);

  private readonly stream$ = new Subject<KafkaEvent>();
  private readonly channel: BroadcastChannel | null = null;

  readonly allEvents$: Observable<KafkaEvent> = this.stream$.asObservable();

  constructor() {
    if (this.isBrowser && typeof BroadcastChannel !== 'undefined') {
      this.channel = new BroadcastChannel('chubb-apac-kafka-bus');
      this.channel.onmessage = (msg: MessageEvent<KafkaEvent>) => {
        this.zone.run(() => this.stream$.next(msg.data));
      };
    }
  }

  publish<T>(event: KafkaEvent<T>): void {
    this.stream$.next(event as KafkaEvent);
    this.channel?.postMessage(event);
  }

  onTopic<T extends Record<string, unknown> = Record<string, unknown>>(
    topic: KafkaTopic
  ): Observable<KafkaEvent<T>> {
    return this.stream$.pipe(
      filter((evt): evt is KafkaEvent<T> => evt.topic === topic)
    );
  }

  ngOnDestroy(): void {
    this.channel?.close();
    this.stream$.complete();
  }
}