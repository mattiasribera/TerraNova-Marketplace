import { Component, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map, switchMap } from 'rxjs';
import { MarketplaceService } from '../../core/marketplace.service';
import { PricePipe } from '../../shared/price.pipe';
import { InquiryForm } from './inquiry-form';
import { PropertyMap } from './property-map';

@Component({
  selector: 'app-property-page',
  imports: [RouterLink, PricePipe, InquiryForm, PropertyMap],
  template: `
    <div class="container section">
      @if (property(); as p) {
        <a routerLink="/propiedades" class="back">&larr; Volver a la búsqueda</a>
        <div class="layout">
          <article>
            <img class="photo" [src]="market.imageUrl(p.imagenUrl)" [alt]="p.titulo" />
            <h1>{{ p.titulo }}</h1>
            <p class="muted">{{ p.direccion }} · {{ p.zona }}</p>
            <p class="price">{{ p.precio | price: p.tipoOperacion }}
              <span class="tag">{{ p.tipoOperacion }}</span>
              @if (p.estado === 'Reservada') { <span class="tag warn">Reservada</span> }
              @if (p.documentacionVerificada) {
                <span class="tag verified" title="Un administrador revisó el folio real de esta propiedad">Papeles verificados</span>
              }
            </p>

            <dl class="facts">
              <div><dt>Tipo</dt><dd>{{ p.tipo }}</dd></div>
              <div><dt>Superficie</dt><dd>{{ p.areaM2 }} m²</dd></div>
              <div><dt>Habitaciones</dt><dd>{{ p.habitaciones }}</dd></div>
              <div><dt>Baños</dt><dd>{{ p.banios }}</dd></div>
              <div><dt>Garajes</dt><dd>{{ p.garajes }}</dd></div>
            </dl>

            @if (p.descripcion) {
              <h2>Descripción</h2>
              <p>{{ p.descripcion }}</p>
            }

            @if (p.latitud && p.longitud) {
              <h2>Ubicación</h2>
              <app-property-map [latitude]="p.latitud" [longitude]="p.longitud" [label]="p.titulo" />
            }

            <aside class="notice">
              Antes de pagar o firmar, verificá el folio real en Derechos Reales y pedí la factura o recibo
              correspondiente. <a routerLink="/legal/impuestos">Guía de impuestos y trámites</a>.
            </aside>
          </article>

          <div class="side">
            <p class="muted">Publicado por <strong>{{ p.anunciante }}</strong></p>
            <app-inquiry-form [propertyId]="p.id" />
          </div>
        </div>
      } @else if (property() === null) {
        <h1>Propiedad no disponible</h1>
        <p>Puede que ya se haya vendido o que el anuncio fue retirado.</p>
        <a routerLink="/propiedades" class="btn">Ver otras propiedades</a>
      } @else {
        <p class="muted">Cargando...</p>
      }
    </div>
  `,
  styles: `
    .back { display: inline-block; margin-bottom: 12px; }
    .layout { display: grid; grid-template-columns: minmax(0, 2fr) minmax(280px, 1fr); gap: 24px; align-items: start; }
    @media (max-width: 860px) { .layout { grid-template-columns: 1fr; } }
    .photo { width: 100%; aspect-ratio: 16 / 9; object-fit: cover; border-radius: 12px; background: var(--border); }
    h1 { margin: 16px 0 4px; }
    .price { font-size: 26px; font-weight: 700; color: var(--brand); display: flex; flex-wrap: wrap; gap: 8px; align-items: center; }
    .tag { font-size: 13px; font-weight: 500; padding: 3px 10px; border-radius: 999px; background: var(--brand-soft); color: var(--brand); }
    .warn { background: #fff3cd; color: #7a5a00; }
    .verified { font-weight: 700; border: 1px solid var(--brand); }
    .facts { display: grid; grid-template-columns: repeat(auto-fit, minmax(110px, 1fr)); gap: 8px; margin: 16px 0; }
    .facts div { background: var(--surface); border: 1px solid var(--border); border-radius: 10px; padding: 10px 12px; }
    dt { font-size: 12px; color: var(--muted); }
    dd { margin: 2px 0 0; font-weight: 600; }
    .notice { margin-top: 24px; padding: 12px 16px; border-left: 4px solid var(--accent); background: var(--surface); font-size: 14px; }
    .side { position: sticky; top: 80px; }
  `,
})
export class PropertyPage {
  protected readonly market = inject(MarketplaceService);
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);

  /** undefined = loading, null = not found */
  protected readonly property = toSignal(
    inject(ActivatedRoute).paramMap.pipe(
      map((params) => Number(params.get('id'))),
      switchMap((id) => this.market.getProperty(id)),
    ),
  );

  constructor() {
    // Title and description are rendered on the server, so search engines and link previews see them
    effect(() => {
      const p = this.property();
      if (!p) return;
      this.title.setTitle(`${p.titulo} - ${p.tipoOperacion} en ${p.zona} | TerraNova`);
      this.meta.updateTag({
        name: 'description',
        content: `${p.tipo} en ${p.tipoOperacion.toLowerCase()}, ${p.areaM2} m², ${p.zona}. ${p.descripcion ?? ''}`.slice(0, 160),
      });
      this.meta.updateTag({ property: 'og:title', content: p.titulo });
      this.meta.updateTag({ property: 'og:image', content: this.market.imageUrl(p.imagenUrl) });
    });
  }
}
