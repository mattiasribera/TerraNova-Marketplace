import { afterNextRender, Component, ElementRef, model, OnDestroy, viewChild } from '@angular/core';
import { loadLeaflet, OSM_ATTRIBUTION, OSM_TILES } from './leaflet';
import type { CircleMarker, Map as LeafletMap } from 'leaflet';

const SANTA_CRUZ: [number, number] = [-17.7833, -63.1821];

/** Click on the map to choose the property location (browser only, like PropertyMap). */
@Component({
  selector: 'app-location-picker',
  template: `
    <div #host class="map"></div>
    <p class="muted hint">
      @if (latitude() !== undefined) {
        Ubicación: {{ latitude()!.toFixed(5) }}, {{ longitude()!.toFixed(5) }}
        <button type="button" class="link" (click)="clear()">Quitar</button>
      } @else {
        Tocá el mapa para marcar la ubicación.
      }
    </p>
  `,
  styles: `
    .map { height: 280px; border-radius: 10px; border: 1px solid var(--border); z-index: 0; }
    .hint { font-size: 13px; margin: 4px 0 0; }
  `,
})
export class LocationPicker implements OnDestroy {
  readonly latitude = model<number | undefined>();
  readonly longitude = model<number | undefined>();

  private readonly host = viewChild.required<ElementRef<HTMLElement>>('host');
  private map?: LeafletMap;
  private marker?: CircleMarker;

  constructor() {
    afterNextRender(async () => {
      const L = await loadLeaflet();
      const lat = this.latitude();
      const lng = this.longitude();
      const start: [number, number] = lat !== undefined && lng !== undefined ? [lat, lng] : SANTA_CRUZ;

      this.map = L.map(this.host().nativeElement).setView(start, lat !== undefined ? 16 : 12);
      L.tileLayer(OSM_TILES, {
        maxZoom: 19,
        attribution: OSM_ATTRIBUTION,
      }).addTo(this.map);

      const place = (point: [number, number]) => {
        this.marker?.remove();
        this.marker = L.circleMarker(point, { radius: 10, color: '#1f5f3f', fillColor: '#2d7a52', fillOpacity: 0.9 }).addTo(this.map!);
      };
      if (lat !== undefined && lng !== undefined) place(start);

      this.map.on('click', (e) => {
        place([e.latlng.lat, e.latlng.lng]);
        this.latitude.set(Number(e.latlng.lat.toFixed(6)));
        this.longitude.set(Number(e.latlng.lng.toFixed(6)));
      });
    });
  }

  protected clear(): void {
    this.marker?.remove();
    this.marker = undefined;
    this.latitude.set(undefined);
    this.longitude.set(undefined);
  }

  ngOnDestroy(): void {
    this.map?.remove();
  }
}
