import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { isPlatformBrowser } from '@angular/common';
import { ApplicationConfig, inject, PLATFORM_ID, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideClientHydration, withEventReplay } from '@angular/platform-browser';
import { provideRouter, withComponentInputBinding, withInMemoryScrolling } from '@angular/router';

import { routes } from './app.routes';
import { authInterceptor } from './core/auth.interceptor';
import { environment } from '../environments/environment';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding(), withInMemoryScrolling({ scrollPositionRestoration: 'top' })),
    // withFetch: required for SSR. Hydration also reuses the server's GET responses (no double request).
    provideHttpClient(withFetch(), withInterceptors([authInterceptor])),
    provideClientHydration(withEventReplay()),
    // Public demo: the free API host idles out; ask it something cheap on the first page load so it
    // is awake by the time the visitor signs in. Fire and forget, no error shown.
    provideAppInitializer(() => {
      if (environment.demo && isPlatformBrowser(inject(PLATFORM_ID))) {
        fetch(`${environment.apiUrl}/api/Demo/Config`, { cache: 'no-store' }).catch(() => undefined);
      }
    }),
  ],
};
