type Leaflet = typeof import('leaflet');

/**
 * Loads Leaflet lazily (browser only). Leaflet is CommonJS, so depending on the bundler
 * the API arrives either as the module itself or under `default`.
 */
export async function loadLeaflet(): Promise<Leaflet> {
  const mod = (await import('leaflet')) as Leaflet & { default?: Leaflet };
  return mod.default ?? mod;
}

export const OSM_TILES = 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png';
export const OSM_ATTRIBUTION = '&copy; colaboradores de OpenStreetMap';
