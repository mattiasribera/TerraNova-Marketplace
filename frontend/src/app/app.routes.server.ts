import { RenderMode, ServerRoute } from '@angular/ssr';

/**
 * Static pages are prerendered at build time; pages with live data
 * are rendered on the server per request so listings are always current.
 */
export const serverRoutes: ServerRoute[] = [
  { path: 'legal/**', renderMode: RenderMode.Prerender },
  // Private pages depend on the token stored in the browser: rendered on the client only
  { path: 'panel', renderMode: RenderMode.Client },
  { path: 'panel/**', renderMode: RenderMode.Client },
  { path: 'ingresar', renderMode: RenderMode.Client },
  { path: 'registro', renderMode: RenderMode.Client },
  { path: '**', renderMode: RenderMode.Server },
];
