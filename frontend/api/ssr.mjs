// Vercel function: every route that is not a static file is rendered by the Angular SSR server.
import { reqHandler } from '../dist/frontend/server/server.mjs';

// Proxy headers Angular may trust here (src/server.ts); the Vercel edge sets them itself.
const TRUSTED = new Set(['x-forwarded-host', 'x-forwarded-proto']);

export default function handler(req, res) {
  // The rewrite passes the original path as ?__path=..., because the function sees its own URL.
  const url = new URL(req.url, 'http://localhost');
  const original = url.searchParams.get('__path');
  if (original !== null) {
    url.searchParams.delete('__path');
    const query = url.searchParams.toString();
    req.url = '/' + original + (query ? '?' + query : '');
  }
  // Any other X-Forwarded-* header (Vercel adds -for, -port...) makes Angular fall back to
  // client-side rendering, so they are dropped before rendering.
  for (const name of Object.keys(req.headers)) {
    if (name.startsWith('x-forwarded-') && !TRUSTED.has(name)) delete req.headers[name];
  }
  return reqHandler(req, res);
}
