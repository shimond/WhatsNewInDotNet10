// No auth code at all: the interceptor handles 401 / 403 for every request.
import { Component, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import { CurrencyPipe } from '@angular/common';

interface Product { id: number; name: string; price: number; }

@Component({
  selector: 'app-products',
  imports: [CurrencyPipe],
  template: `
    @for (p of products(); track p.id) {
      <p>{{ p.name }} {{ p.price | currency:'ILS' }}</p>
    } @empty {
      <p>Loading…</p>
    }
  `,
})
export class ProductsComponent {
  private http = inject(HttpClient);
  products = toSignal(this.http.get<Product[]>('/api/products'));
}
