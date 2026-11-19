import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MarketplaceService } from '../../core/marketplace.service';
import { Listing } from '../../core/panel.models';
import { PanelService } from '../../core/panel.service';
import { LocationPicker } from '../../shared/location-picker';
import { ListingDocuments } from './listing-documents';

const EMPTY: Listing = {
  id: 0, titulo: '', tipo: 'Casa', tipoOperacion: 'Venta', direccion: '', zona: '', precio: 0, areaM2: 0,
  habitaciones: 0, banios: 0, garajes: 0, estado: 'Disponible', destacada: false,
};

@Component({
  selector: 'app-listing-form-page',
  imports: [FormsModule, RouterLink, LocationPicker, ListingDocuments],
  template: `
    <a routerLink="/panel/propiedades">&larr; Mis propiedades</a>
    <h1>{{ listing().id ? 'Editar propiedad' : 'Publicar propiedad' }}</h1>

    @if (loaded()) {
      <form class="box" (ngSubmit)="save()">
        <label>Título <input name="titulo" [(ngModel)]="listing().titulo" required maxlength="150" placeholder="Casa con jardín en Equipetrol" /></label>
        <div class="row">
          <label>Operación
            <select name="op" [(ngModel)]="listing().tipoOperacion"><option>Venta</option><option>Alquiler</option></select>
          </label>
          <label>Tipo
            <select name="tipo" [(ngModel)]="listing().tipo">
              @for (t of types; track t) { <option>{{ t }}</option> }
            </select>
          </label>
          <label>Estado
            <select name="estado" [(ngModel)]="listing().estado">
              @for (s of statuses; track s) { <option>{{ s }}</option> }
            </select>
          </label>
        </div>
        <div class="row">
          <label>Precio en $ {{ listing().tipoOperacion === 'Alquiler' ? '(por mes)' : '' }}
            <input name="precio" type="number" min="1" [(ngModel)]="listing().precio" required />
          </label>
          <label>Superficie m² <input name="area" type="number" min="1" [(ngModel)]="listing().areaM2" required /></label>
        </div>
        <div class="row">
          <label>Habitaciones <input name="hab" type="number" min="0" [(ngModel)]="listing().habitaciones" /></label>
          <label>Baños <input name="ban" type="number" min="0" [(ngModel)]="listing().banios" /></label>
          <label>Garajes <input name="gar" type="number" min="0" [(ngModel)]="listing().garajes" /></label>
        </div>
        <div class="row">
          <label>Dirección <input name="dir" [(ngModel)]="listing().direccion" required /></label>
          <label>Zona / barrio <input name="zona" [(ngModel)]="listing().zona" required placeholder="Equipetrol" /></label>
        </div>
        <label>Descripción <textarea name="desc" rows="4" [(ngModel)]="listing().descripcion"></textarea></label>
        <label>N.º de folio real (Derechos Reales, opcional)
          <input name="folio" [(ngModel)]="listing().folioReal" maxlength="50" />
        </label>

        <div>
          <span class="lbl">Foto principal</span>
          <div class="photo">
            <img [src]="market.imageUrl(listing().imagenUrl)" alt="" />
            <label class="btn outline small upload">
              {{ uploading() ? 'Subiendo...' : 'Elegir foto' }}
              <input type="file" accept="image/jpeg,image/png,image/webp" (change)="upload($event)" hidden />
            </label>
          </div>
        </div>

        <div>
          <span class="lbl">Ubicación</span>
          <app-location-picker
            [latitude]="listing().latitud"
            (latitudeChange)="listing().latitud = $event"
            [longitude]="listing().longitud"
            (longitudeChange)="listing().longitud = $event" />
        </div>

        <label class="check"><input type="checkbox" name="dest" [(ngModel)]="listing().destacada" /> Destacar (según tu plan)</label>

        @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
        <div class="actions">
          <button class="btn" type="submit" [disabled]="saving() || uploading()">{{ saving() ? 'Guardando...' : 'Guardar' }}</button>
          <a class="btn outline" routerLink="/panel/propiedades">Cancelar</a>
        </div>
      </form>

      @if (listing().id > 0) {
        <app-listing-documents [propertyId]="listing().id" />
      } @else {
        <p class="muted hint">Guardá la propiedad para poder subir sus documentos.</p>
      }
    } @else {
      <p class="muted">Cargando...</p>
    }
  `,
  styles: `
    .lbl { display: block; font-size: 14px; margin-bottom: 4px; }
    .photo { display: flex; gap: 12px; align-items: center; }
    .photo img { width: 160px; height: 110px; object-fit: cover; border-radius: 8px; background: var(--border); }
    .upload { cursor: pointer; }
    .actions { display: flex; gap: 8px; }
    .hint { margin-top: 16px; }
  `,
})
export class ListingFormPage implements OnInit {
  /** Route param ":id" (bound with withComponentInputBinding). Undefined for a new listing. */
  readonly id = input<string>();

  private readonly panel = inject(PanelService);
  private readonly router = inject(Router);
  protected readonly market = inject(MarketplaceService);

  protected readonly types = ['Casa', 'Departamento', 'Terreno', 'Oficina', 'Local'];
  protected readonly statuses = ['Disponible', 'Reservada', 'Vendida', 'Retirada'];
  protected readonly listing = signal<Listing>({ ...EMPTY });
  protected readonly loaded = signal(false);
  protected readonly saving = signal(false);
  protected readonly uploading = signal(false);
  protected readonly error = signal('');

  ngOnInit(): void {
    const id = Number(this.id());
    if (!id) {
      this.loaded.set(true);
      return;
    }
    this.panel.myListings().subscribe({
      next: (list) => {
        const found = list.find((l) => l.id === id);
        if (!found) {
          this.router.navigate(['/panel/propiedades']);
          return;
        }
        this.listing.set({ ...found });
        this.loaded.set(true);
      },
      error: (e: Error) => this.error.set(e.message),
    });
  }

  protected upload(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    if (file.size > 5 * 1024 * 1024) {
      this.error.set('La foto no puede pesar más de 5 MB.');
      return;
    }
    this.uploading.set(true);
    this.error.set('');
    this.panel.uploadPhoto(file).subscribe({
      next: (path) => {
        this.listing.update((l) => ({ ...l, imagenUrl: path }));
        this.uploading.set(false);
      },
      error: (e: Error) => {
        this.error.set(e.message);
        this.uploading.set(false);
      },
    });
  }

  protected save(): void {
    const l = this.listing();
    if (!l.titulo.trim() || !l.direccion.trim() || !l.zona.trim() || !(l.precio > 0) || !(l.areaM2 > 0)) {
      this.error.set('Completá título, dirección, zona, precio y superficie.');
      return;
    }
    this.saving.set(true);
    this.error.set('');
    this.panel.saveListing(l).subscribe({
      next: () => this.router.navigate(['/panel/propiedades']),
      error: (e: Error) => {
        this.error.set(e.message);
        this.saving.set(false);
      },
    });
  }
}
