import { RenderMode, ServerRoute } from '@angular/ssr';

/**
 * Static pages are prerendered at build time; pages with live data
 * are rendered on the server per request so listings are always current.
 */
export const serverRoutes: ServerRoute[] = [
  { path: 'legal/**', renderMode: RenderMode.Prerender },
  { path: '**', renderMode: RenderMode.Server },
];
