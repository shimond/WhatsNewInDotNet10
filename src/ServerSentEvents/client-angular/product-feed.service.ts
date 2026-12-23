// Option A: send the Bearer header with @microsoft/fetch-event-source
//   npm install @microsoft/fetch-event-source
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { fetchEventSource } from '@microsoft/fetch-event-source';
import { AuthService } from './auth.service';          // your existing auth service (module: Authentication)
import { environment } from '../environments/environment';

export interface StockEvent { productId: number; name: string; quantity: number; }

export class UnauthorizedError extends Error {}

@Injectable({ providedIn: 'root' })
export class ProductFeedService {
  private auth = inject(AuthService);

  /** Emits every stockChanged / productDeleted event while subscribed. */
  stock$ = new Observable<{ type: string; data: StockEvent }>(sub => {
    const ctrl = new AbortController();

    fetchEventSource(`${environment.api}/products/stream`, {
      // The header is read once per subscription. After a 401 we stop, the app refreshes
      // the token, and the component subscribes again.
      headers: { Authorization: `Bearer ${this.auth.token()}` },
      signal: ctrl.signal,

      onopen: async res => {
        if (res.status === 401) throw new UnauthorizedError('Token expired or missing');
        if (!res.ok) throw new Error(`Stream failed with ${res.status}`);
      },

      onmessage: ev => {
        if (ev.event === 'stockChanged' || ev.event === 'productDeleted') {
          sub.next({ type: ev.event, data: JSON.parse(ev.data) });
        }
      },

      // Return nothing = retry with backoff. Throw = stop for good.
      onerror: err => {
        if (err instanceof UnauthorizedError) {
          sub.error(err);
          throw err;
        }
      },
    });

    return () => ctrl.abort();   // unsubscribe closes the stream
  });
}

// In a component:
//   private feed = inject(ProductFeedService);
//   lastEvent = toSignal(this.feed.stock$);
