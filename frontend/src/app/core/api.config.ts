import { InjectionToken } from '@angular/core';

/** Base URL of TerraNova.Api. Override it in app.config.ts for production. */
export const API_URL = new InjectionToken<string>('API_URL', {
  factory: () => 'http://localhost:5160',
});
