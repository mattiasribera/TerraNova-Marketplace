import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MarketplaceService } from '../../core/marketplace.service';
import { Listing } from '../../core/panel.models';
import { PanelService } from '../../core/panel.service';
import { PricePipe } from '../../shared/price.pipe';

@Component({
  selector: 'app-listings-page',
  imports: [RouterLink, PricePipe],
  template: `
    <div class="head">
      <h1>Mis propiedades</h1>
      <a class="btn" routerLink="/panel/propiedades/nueva">Nueva</a>
    </div>
    @if (message()) { <p class="info" role="status">{{ message() }}</p> }
    @if (listings(); as list) {
      <div class="list">
        @for (l of list; track l.id) {
          <article class="row" [class.off]="l.estado === 'Retirada' || l.estado === 'Vendida'">
            <img [src]="market.imageUrl(l.imagenUrl)" alt="" />
            <div class="info-col">
              <strong>{{ l.titulo }}</strong>
              <span class="muted">{{ l.zona }} · {{ l.precio | price: l.tipoOperacion }}</span>
              <span>
                <span class="tag">{{ l.estado }}</span>
                @if (l.destacada) { <span class="tag accent">Destacada</span> }
                @if (l.documentacionVerificada) { <span class="tag verified">Papeles verificados</span> }
                @if (l.documentosPendientes) {
                  <span class="tag accent">{{ l.documentosPendientes }} {{ l.documentosPendientes === 1 ? 'documento' : 'documentos' }} en revisión</span>
                }
                @if (l.consultasNuevas) { <a routerLink="/panel/consultas" class="tag new">{{ l.consultasNuevas }} consultas nuevas</a> }
              </span>
            </div>
            <div class="row-actions">
              <a class="btn outline small" [routerLink]="['/panel/propiedades', l.id]">Editar</a>
              @if (l.estado !== 'Retirada') {
                <button class="btn outline small" (click)="withdraw(l)">Retirar</button>
              }
            </div>
          </article>
        } @empty {
          <p>Todavía no publicaste propiedades. <a routerLink="/panel/propiedades/nueva">Publicá la primera</a>.</p>
        }
      </div>
    } @else {
      <p class="muted">Cargando...</p>
    }
  `,
  styles: `
    .head { display: flex; justify-content: space-between; align-items: center; }
    .list { display: grid; gap: 10px; }
    .row { display: grid; grid-template-columns: 96px minmax(0, 1fr) auto; gap: 12px; align-items: center; padding: 10px; background: var(--surface); border: 1px solid var(--border); border-radius: 12px; }
    .row.off { opacity: 0.6; }
    .row img { width: 96px; height: 72px; object-fit: cover; border-radius: 8px; }
    .info-col { display: grid; gap: 2px; min-width: 0; }
    .tag { display: inline-block; margin: 2px 4px 0 0; font-size: 12px; padding: 2px 8px; border-radius: 999px; background: var(--brand-soft); color: var(--brand); text-decoration: none; }
    .tag.accent { background: #fff3cd; color: #6b5000; }
    .tag.new { background: var(--brand); color: #fff; }
    .tag.verified { font-weight: 600; }
    .row-actions { display: flex; gap: 6px; flex-wrap: wrap; justify-content: flex-end; }
    @media (max-width: 560px) { .row { grid-template-columns: 72px minmax(0, 1fr); } .row img { width: 72px; height: 56px; } .row-actions { grid-column: 1 / -1; justify-content: flex-start; } }
  `,
})
export class ListingsPage {
  private readonly panel = inject(PanelService);
  protected readonly market = inject(MarketplaceService);
  protected readonly listings = signal<Listing[] | undefined>(undefined);
  protected readonly message = signal('');

  constructor() {
    this.load();
  }

  protected withdraw(listing: Listing): void {
    if (!confirm(`¿Retirar "${listing.titulo}"? Deja de mostrarse y libera un cupo de tu plan.`)) return;
    this.panel.withdrawListing(listing.id).subscribe({
      next: (m) => {
        this.message.set(m);
        this.load();
      },
      error: (e: Error) => this.message.set(e.message),
    });
  }

  private load(): void {
    this.panel.myListings().subscribe({
      next: (list) => this.listings.set(list),
      error: (e: Error) => {
        this.message.set(e.message);
        this.listings.set([]);
      },
    });
  }
}
