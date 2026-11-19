import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MarketplaceService } from '../../core/marketplace.service';

@Component({
  selector: 'app-plans-page',
  imports: [DecimalPipe, RouterLink],
  template: `
    <div class="container section">
      <h1>Publicá tu propiedad</h1>
      <p class="muted lead">
        Cobramos solo por publicar y destacar. No cobramos comisión por la venta o el alquiler
        y nunca manejamos el dinero de la operación: comprador y dueño acuerdan directamente.
      </p>

      <div class="plans">
        @for (plan of plans(); track plan.id) {
          <div class="plan" [class.popular]="plan.nombre === 'Profesional'">
            <h2>{{ plan.nombre }}</h2>
            <p class="muted">{{ plan.descripcion }}</p>
            <p class="price">
              @if (plan.precioMensualBs === 0) { Gratis } @else { Bs {{ plan.precioMensualBs | number: '1.0-0' }} <small>/mes</small> }
            </p>
            <ul>
              <li>Hasta {{ plan.maxPublicaciones }} {{ plan.maxPublicaciones === 1 ? 'publicación' : 'publicaciones' }}</li>
              <li>{{ plan.maxDestacadas || 'Sin' }} {{ plan.maxDestacadas === 1 ? 'destacada' : 'destacadas' }}</li>
              <li>Consultas y pedidos de visita ilimitados</li>
            </ul>
            <button class="btn" disabled title="Disponible pronto">Próximamente</button>
          </div>
        }
      </div>

      <p class="muted small">
        Precios con factura. Al publicar declarás ser el dueño o estar autorizado por él.
        Ver <a routerLink="/legal/terminos">términos y condiciones</a>.
      </p>
    </div>
  `,
  styles: `
    .lead { max-width: 720px; }
    .plans { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: 16px; margin: 24px 0; }
    .plan { display: flex; flex-direction: column; gap: 8px; padding: 20px; background: var(--surface); border: 1px solid var(--border); border-radius: 12px; }
    .popular { border: 2px solid var(--brand); }
    h2 { margin: 0; }
    .price { font-size: 28px; font-weight: 700; color: var(--brand); margin: 8px 0; }
    ul { padding-left: 18px; margin: 0 0 12px; flex: 1; }
    .small { font-size: 13px; }
  `,
})
export class PlansPage {
  protected readonly plans = toSignal(inject(MarketplaceService).getPlans(), { initialValue: [] });
}
