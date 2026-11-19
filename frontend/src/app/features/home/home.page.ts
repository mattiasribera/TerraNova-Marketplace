import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { MarketplaceService } from '../../core/marketplace.service';
import { PropertyCard } from '../../shared/property-card';

@Component({
  selector: 'app-home-page',
  imports: [FormsModule, RouterLink, PropertyCard],
  template: `
    <section class="hero">
      <div class="container">
        <h1>Encontrá tu próximo hogar en Santa Cruz</h1>
        <p>Comprá o alquilá directo con el dueño o su agente. Sin intermediarios ocultos.</p>
        <form class="search" (ngSubmit)="search()">
          <select name="operacion" [(ngModel)]="operation" aria-label="Operación">
            <option value="Venta">Comprar</option>
            <option value="Alquiler">Alquilar</option>
          </select>
          <select name="zona" [(ngModel)]="zone" aria-label="Zona">
            <option value="">Todas las zonas</option>
            @for (z of options()?.zonas; track z) {
              <option [value]="z">{{ z }}</option>
            }
          </select>
          <button type="submit" class="btn">Buscar</button>
        </form>
      </div>
    </section>

    <section class="container section">
      <div class="section-head">
        <h2>Propiedades destacadas</h2>
        <a routerLink="/propiedades">Ver todas</a>
      </div>
      <div class="grid">
        @for (p of featured(); track p.id) {
          <app-property-card [property]="p" />
        } @empty {
          <p class="muted">Todavía no hay propiedades publicadas.</p>
        }
      </div>
    </section>

    <section class="container section how">
      <h2>¿Cómo funciona?</h2>
      <div class="steps">
        <div><strong>1. Buscá</strong><p>Filtrá por zona, precio y tipo de operación.</p></div>
        <div><strong>2. Consultá</strong><p>Escribile al anunciante o pedí una visita en el horario que te quede bien.</p></div>
        <div><strong>3. Cerrá el trato</strong><p>Acordás directamente con el dueño. Te dejamos una guía de impuestos y trámites.</p></div>
      </div>
      <p><a routerLink="/planes" class="btn outline">Quiero publicar mi propiedad</a></p>
    </section>
  `,
  styles: `
    .hero { background: linear-gradient(135deg, var(--brand) 0%, #2d7a52 100%); color: #fff; padding: 64px 0 56px; }
    .hero h1 { margin: 0 0 8px; font-size: clamp(26px, 4vw, 40px); }
    .hero p { margin: 0 0 24px; opacity: 0.9; }
    .search { display: flex; flex-wrap: wrap; gap: 8px; background: #fff; padding: 8px; border-radius: 12px; max-width: 640px; }
    .search select { flex: 1 1 160px; border: none; }
    .section-head { display: flex; justify-content: space-between; align-items: baseline; }
    .steps { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 16px; }
    .steps div { background: var(--surface); border: 1px solid var(--border); border-radius: 12px; padding: 16px; }
    .steps p { margin: 6px 0 0; color: var(--muted); }
  `,
})
export class HomePage {
  private readonly market = inject(MarketplaceService);
  private readonly router = inject(Router);

  protected operation = 'Venta';
  protected zone = '';
  protected readonly options = toSignal(this.market.getFilterOptions());
  protected readonly featured = toSignal(
    this.market.search({ tamanio: 6 }).pipe(map((page) => page.elementos)),
    { initialValue: [] },
  );

  protected search(): void {
    this.router.navigate(['/propiedades'], {
      queryParams: { operacion: this.operation, zona: this.zone || null },
    });
  }
}
