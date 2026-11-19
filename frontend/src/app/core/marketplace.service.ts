import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, map, Observable, of, throwError } from 'rxjs';
import { API_URL } from './api.config';
import {
  ApiResponse, CatalogFilters, FilterOptions, NewInquiry, Page, Plan, PublicProperty,
} from './models';

const EMPTY_PAGE: Page<PublicProperty> = { elementos: [], total: 0, pagina: 1, tamanioPagina: 12 };

/** Client for the public (anonymous) endpoints of TerraNova.Api. */
@Injectable({ providedIn: 'root' })
export class MarketplaceService {
  private readonly http = inject(HttpClient);
  readonly apiOrigin = inject(API_URL);
  private readonly baseUrl = `${this.apiOrigin}/api/Publico`;

  search(filters: CatalogFilters): Observable<Page<PublicProperty>> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      if (value !== undefined && value !== null && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return this.http
      .get<ApiResponse<Page<PublicProperty>>>(`${this.baseUrl}/Propiedades`, { params })
      .pipe(map((r) => r.valor ?? EMPTY_PAGE));
  }

  /** Emits null when the property does not exist or is no longer published. */
  getProperty(id: number): Observable<PublicProperty | null> {
    return this.http.get<ApiResponse<PublicProperty>>(`${this.baseUrl}/Propiedades/${id}`).pipe(
      map((r) => r.valor ?? null),
      catchError((e: HttpErrorResponse) => (e.status === 404 ? of(null) : throwError(() => e))),
    );
  }

  getFilterOptions(): Observable<FilterOptions> {
    return this.http
      .get<ApiResponse<FilterOptions>>(`${this.baseUrl}/Filtros`)
      .pipe(map((r) => r.valor ?? { zonas: [], tipos: [] }));
  }

  getPlans(): Observable<Plan[]> {
    return this.http.get<ApiResponse<Plan[]>>(`${this.baseUrl}/Planes`).pipe(map((r) => r.valor ?? []));
  }

  /** Emits the confirmation message; errors carry a user-facing message. */
  sendInquiry(inquiry: NewInquiry): Observable<string> {
    return this.http.post<ApiResponse<number>>(`${this.baseUrl}/Consultas`, inquiry).pipe(
      map((r) => r.mensaje ?? 'Consulta enviada'),
      catchError((e: HttpErrorResponse) => {
        const message =
          e.status === 429
            ? 'Enviaste demasiadas consultas seguidas. Intentá de nuevo en unos minutos.'
            : ((e.error as ApiResponse<number> | null)?.mensaje ?? 'No se pudo enviar la consulta.');
        return throwError(() => new Error(message));
      }),
    );
  }

  /** Images are either absolute URLs or paths served by the API (/imagenes/...). */
  imageUrl(path?: string): string {
    if (!path) return '/placeholder.svg';
    if (/^https?:\/\//.test(path)) return path;
    return `${this.apiOrigin}${path.startsWith('/') ? '' : '/'}${path}`;
  }
}
