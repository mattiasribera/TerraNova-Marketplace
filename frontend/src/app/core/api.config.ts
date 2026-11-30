import { InjectionToken } from '@angular/core';
import { environment } from '../../environments/environment';

/** Base URL of TerraNova.Api, per build configuration (src/environments). */
export const API_URL = new InjectionToken<string>('API_URL', {
  factory: () => environment.apiUrl,
});
