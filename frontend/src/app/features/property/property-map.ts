import { afterNextRender, Component, ElementRef, input, OnDestroy, viewChild } from '@angular/core';
import { loadLeaflet, OSM_ATTRIBUTION, OSM_TILES } from '../../shared/leaflet';
import type { Map as LeafletMap } from 'leaflet';

/**
 * OpenStreetMap through Leaflet. Leaflet touches `window`, so it is imported
 * only in the browser (afterNextRender never runs during server-side rendering).
 */
@Component({
  selector: 'app-property-map',
  template: `<div #host class="map" role="img" [attr.aria-label]="'Ubicación de ' + label()"></div>`,
  styles: `.map { height: 320px; border-radius: 12px; border: 1px solid var(--border); z-index: 0; }`,
})
export class PropertyMap implements OnDestroy {
  readonly latitude = input.required<number>();
  readonly longitude = input.required<number>();
  readonly label = input('');

  private readonly host = viewChild.required<ElementRef<HTMLElement>>('host');
  private map?: LeafletMap;

  constructor() {
    afterNextRender(async () => {
      const L = await loadLeaflet();
      const position: [number, number] = [this.latitude(), this.longitude()];
      this.map = L.map(this.host().nativeElement, { scrollWheelZoom: false }).setView(position, 15);
      L.tileLayer(OSM_TILES, {
        maxZoom: 19,
        attribution: OSM_ATTRIBUTION,
      }).addTo(this.map);
      // Circle marker avoids Leaflet's default icon images (which need extra asset config)
      L.circleMarker(position, { radius: 10, color: '#1f5f3f', fillColor: '#2d7a52', fillOpacity: 0.9 })
        .addTo(this.map)
        .bindPopup(this.label());
    });
  }

  ngOnDestroy(): void {
    this.map?.remove();
  }
}
