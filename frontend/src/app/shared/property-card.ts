import { Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MarketplaceService } from '../core/marketplace.service';
import { PublicProperty } from '../core/models';
import { PricePipe } from './price.pipe';

@Component({
  selector: 'app-property-card',
  imports: [RouterLink, PricePipe],
  template: `
    @let p = property();
    <a class="card" [routerLink]="['/propiedad', p.id]">
      <div class="photo">
        <img [src]="market.imageUrl(p.imagenUrl)" [alt]="p.titulo" loading="lazy" />
        <span class="badge">{{ p.tipoOperacion }}</span>
        @if (p.destacada) {
          <span class="badge featured">Destacada</span>
        }
      </div>
      <div class="body">
        <strong class="price">{{ p.precio | price: p.tipoOperacion }}</strong>
        @if (p.documentacionVerificada) {
          <span class="verified" title="Un administrador revisó el folio real de esta propiedad">Papeles verificados</span>
        }
        <h3>{{ p.titulo }}</h3>
        <p class="muted">{{ p.zona }} · {{ p.tipo }}</p>
        <p class="muted">
          {{ p.areaM2 }} m²
          @if (p.habitaciones) { · {{ p.habitaciones }} hab. }
          @if (p.banios) { · {{ p.banios }} baños }
        </p>
      </div>
    </a>
  `,
  styles: `
    .card {
      display: block; height: 100%; overflow: hidden; color: inherit; text-decoration: none;
      background: var(--surface); border: 1px solid var(--border); border-radius: 12px;
      transition: box-shadow 0.15s, transform 0.15s;
    }
    .card:hover { box-shadow: 0 6px 20px rgb(0 0 0 / 0.08); transform: translateY(-2px); }
    .photo { position: relative; aspect-ratio: 4 / 3; background: var(--border); }
    .photo img { width: 100%; height: 100%; object-fit: cover; display: block; }
    .badge {
      position: absolute; top: 10px; left: 10px; padding: 3px 9px; border-radius: 999px;
      background: var(--brand); color: #fff; font-size: 12px;
    }
    .featured { left: auto; right: 10px; background: var(--accent); color: #1a1a1a; }
    .body { padding: 14px 16px 16px; }
    .price { font-size: 20px; color: var(--brand); }
    .verified {
      display: inline-block; margin-left: 8px; padding: 2px 8px; border-radius: 999px; vertical-align: 3px;
      background: var(--brand-soft); color: var(--brand); font-size: 12px; font-weight: 600;
    }
    h3 { margin: 6px 0 4px; font-size: 16px; }
    .muted { margin: 2px 0; color: var(--muted); font-size: 14px; }
  `,
})
export class PropertyCard {
  readonly property = input.required<PublicProperty>();
  protected readonly market = inject(MarketplaceService);
}
