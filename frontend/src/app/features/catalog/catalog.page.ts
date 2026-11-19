import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Params, Router } from '@angular/router';
import { map, switchMap } from 'rxjs';
import { MarketplaceService } from '../../core/marketplace.service';
import { CatalogFilters } from '../../core/models';
import { PropertyCard } from '../../shared/property-card';

const PAGE_SIZE = 12;

/** Filters live in the URL (?operacion=Venta&zona=Norte...) so results can be shared and indexed. */
function toFilters(params: Params): CatalogFilters {
  const num = (key: string) => (params[key] ? Number(params[key]) : undefined);
  return {
    operacion: params['operacion'],
    tipo: params['tipo'],
    zona: params['zona'],
    precioMin: num('precioMin'),
    precioMax: num('precioMax'),
    habitaciones: num('habitaciones'),
    orden: params['orden'],
    pagina: num('pagina') ?? 1,
    tamanio: PAGE_SIZE,
  };
}

@Component({
  selector: 'app-catalog-page',
  imports: [FormsModule, PropertyCard],
  template: `
    <div class="container section">
      <h1>Propiedades</h1>

      <form class="filters" (ngSubmit)="apply()">
        <select name="operacion" [(ngModel)]="draft.operacion" aria-label="Operación">
          <option [ngValue]="undefined">Venta y alquiler</option>
          <option value="Venta">Venta</option>
          <option value="Alquiler">Alquiler</option>
        </select>
        <select name="tipo" [(ngModel)]="draft.tipo" aria-label="Tipo">
          <option [ngValue]="undefined">Todos los tipos</option>
          @for (t of options()?.tipos; track t) { <option [value]="t">{{ t }}</option> }
        </select>
        <select name="zona" [(ngModel)]="draft.zona" aria-label="Zona">
          <option [ngValue]="undefined">Todas las zonas</option>
          @for (z of options()?.zonas; track z) { <option [value]="z">{{ z }}</option> }
        </select>
        <input name="precioMin" type="number" min="0" placeholder="Precio mín. $" [(ngModel)]="draft.precioMin" />
        <input name="precioMax" type="number" min="0" placeholder="Precio máx. $" [(ngModel)]="draft.precioMax" />
        <select name="habitaciones" [(ngModel)]="draft.habitaciones" aria-label="Habitaciones">
          <option [ngValue]="undefined">Habitaciones</option>
          @for (n of [1, 2, 3, 4]; track n) { <option [ngValue]="n">{{ n }}+</option> }
        </select>
        <select name="orden" [(ngModel)]="draft.orden" aria-label="Orden">
          <option [ngValue]="undefined">Más recientes</option>
          <option value="precio_asc">Menor precio</option>
          <option value="precio_desc">Mayor precio</option>
        </select>
        <button type="submit" class="btn">Filtrar</button>
        <button type="button" class="btn outline" (click)="clear()">Limpiar</button>
      </form>

      @if (result(); as page) {
        <p class="muted">{{ page.total }} {{ page.total === 1 ? 'resultado' : 'resultados' }}</p>
        <div class="grid">
          @for (p of page.elementos; track p.id) {
            <app-property-card [property]="p" />
          } @empty {
            <p>No encontramos propiedades con esos filtros.</p>
          }
        </div>
        @if (pages() > 1) {
          <nav class="pager" aria-label="Páginas">
            <button class="btn outline" [disabled]="page.pagina <= 1" (click)="goTo(page.pagina - 1)">Anterior</button>
            <span>Página {{ page.pagina }} de {{ pages() }}</span>
            <button class="btn outline" [disabled]="page.pagina >= pages()" (click)="goTo(page.pagina + 1)">Siguiente</button>
          </nav>
        }
      } @else {
        <p class="muted">Cargando...</p>
      }
    </div>
  `,
  styles: `
    .filters { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 8px; margin-bottom: 16px; }
    .pager { display: flex; justify-content: center; align-items: center; gap: 16px; margin-top: 24px; }
  `,
})
export class CatalogPage {
  private readonly market = inject(MarketplaceService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected draft: CatalogFilters = toFilters(this.route.snapshot.queryParams);
  protected readonly options = toSignal(this.market.getFilterOptions());
  protected readonly result = toSignal(
    this.route.queryParams.pipe(
      map(toFilters),
      switchMap((filters) => this.market.search(filters)),
    ),
  );
  protected readonly pages = computed(() => {
    const page = this.result();
    return page ? Math.ceil(page.total / page.tamanioPagina) : 0;
  });

  protected apply(): void {
    this.navigate({ ...this.draft, pagina: undefined });
  }

  protected clear(): void {
    this.draft = {};
    this.navigate({});
  }

  protected goTo(page: number): void {
    this.navigate({ ...toFilters(this.route.snapshot.queryParams), pagina: page });
  }

  private navigate(filters: CatalogFilters): void {
    const { tamanio, ...visible } = filters;
    const queryParams = Object.fromEntries(
      Object.entries(visible).filter(([key, v]) => v !== undefined && v !== null && v !== '' && !(key === 'pagina' && v === 1)),
    );
    this.router.navigate([], { queryParams });
  }
}
