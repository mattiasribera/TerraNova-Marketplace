import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, map, Observable, throwError } from 'rxjs';
import { API_URL } from './api.config';
import { ApiResponse } from './models';
import {
  AdminAdvertiser,
  AdminAdvertiserDetail,
  AdminSummary,
  AdvertiserProfile,
  AdvertiserStatus,
  DocumentType,
  Inquiry,
  Listing,
  PendingAdvertiser,
  PropertyDocument,
  Subscription,
} from './panel.models';

/** Authenticated endpoints used by the web panel (the token is added by authInterceptor). */
@Injectable({ providedIn: 'root' })
export class PanelService {
  private readonly http = inject(HttpClient);
  private readonly api = `${inject(API_URL)}/api`;

  // ----- Advertiser account -----
  profile(): Observable<AdvertiserProfile> {
    return this.get<AdvertiserProfile>('/Cuenta/Perfil');
  }
  updateProfile(telefono: string, nit?: string): Observable<string> {
    return this.send('put', '/Cuenta/Perfil', { telefono, nit });
  }

  // ----- Listings -----
  myListings(): Observable<Listing[]> {
    return this.get<Listing[]>('/Anuncio/Mios');
  }
  saveListing(listing: Listing): Observable<string> {
    return listing.id
      ? this.send('put', `/Anuncio/Modificar/${listing.id}`, listing)
      : this.send('post', '/Anuncio/Guardar', listing);
  }
  withdrawListing(id: number): Observable<string> {
    return this.send('put', `/Anuncio/Retirar/${id}`, {});
  }
  /** Uploads a photo and returns the stored path (imagenes/propiedades/...). */
  uploadPhoto(file: File): Observable<string> {
    const form = new FormData();
    form.append('archivo', file);
    return this.http.post<ApiResponse<string>>(`${this.api}/Imagen/Subir/propiedades`, form).pipe(
      map((r) => {
        if (!r.esCorrecto || !r.valor) throw new Error(r.mensaje ?? 'No se pudo subir la foto');
        return r.valor;
      }),
      catchError((e) => throwError(() => (e instanceof HttpErrorResponse ? this.error(e) : e))),
    );
  }

  // ----- Property documents (owner advertiser or Admin) -----
  propertyDocuments(propertyId: number): Observable<PropertyDocument[]> {
    return this.get<PropertyDocument[]>(`/Documento/Propiedad/${propertyId}`);
  }
  /** Uploads a private document image of the advertiser's own listing. */
  uploadDocument(propertyId: number, type: DocumentType, file: File): Observable<PropertyDocument> {
    const form = new FormData();
    form.append('archivo', file);
    const url = `${this.api}/Documento/Subir/${propertyId}?tipo=${encodeURIComponent(type)}`;
    return this.http.post<ApiResponse<PropertyDocument>>(url, form).pipe(
      map((r) => {
        if (!r.esCorrecto || !r.valor) throw new Error(r.mensaje ?? 'No se pudo subir el documento');
        return r.valor;
      }),
      catchError((e) => throwError(() => (e instanceof HttpErrorResponse ? this.error(e) : e))),
    );
  }
  deleteDocument(id: number): Observable<string> {
    return this.send('delete', `/Documento/${id}`);
  }
  /** Watermarked copy of a document (JPEG). The original is never served. */
  viewDocument(id: number): Observable<Blob> {
    return this.http.get(`${this.api}/Documento/Ver/${id}`, { responseType: 'blob' }).pipe(
      catchError((e: HttpErrorResponse) => throwError(() => this.error(e))),
    );
  }

  // ----- Inquiries -----
  inquiries(status?: string): Observable<Inquiry[]> {
    return this.get<Inquiry[]>(`/Consulta/Lista${status ? `?estado=${status}` : ''}`);
  }
  setInquiryStatus(id: number, status: string): Observable<string> {
    return this.send('put', `/Consulta/CambiarEstado/${id}?estado=${status}`, {});
  }

  // ----- Plans and payments -----
  paymentInstructions(): Observable<string> {
    return this.get<string>('/Suscripcion/Instrucciones');
  }
  mySubscriptions(): Observable<Subscription[]> {
    return this.get<Subscription[]>('/Suscripcion/Mias');
  }
  requestPlan(idPlan: number, metodoPago: string, referenciaPago: string): Observable<string> {
    return this.send('post', '/Suscripcion/Solicitar', { idPlan, metodoPago, referenciaPago });
  }

  // ----- Admin -----
  subscriptions(status?: string): Observable<Subscription[]> {
    return this.get<Subscription[]>(`/Suscripcion/Lista${status ? `?estado=${status}` : ''}`);
  }
  approvePayment(id: number, numeroFactura: string): Observable<string> {
    return this.send('put', `/Suscripcion/Aprobar/${id}`, { numeroFactura });
  }
  rejectPayment(id: number, motivo: string): Observable<string> {
    return this.send('put', `/Suscripcion/Rechazar/${id}`, { motivo });
  }
  pendingAdvertisers(): Observable<PendingAdvertiser[]> {
    return this.get<PendingAdvertiser[]>('/Verificacion/Pendientes');
  }
  verifyAdvertiser(id: number): Observable<string> {
    return this.send('put', `/Verificacion/Aprobar/${id}`, {});
  }
  observeAdvertiser(id: number, motivo: string): Observable<string> {
    return this.send('put', `/Verificacion/Observar/${id}`, { motivo });
  }

  pendingDocuments(): Observable<PropertyDocument[]> {
    return this.get<PropertyDocument[]>('/Documento/Pendientes');
  }
  approveDocument(id: number): Observable<string> {
    return this.send('put', `/Documento/Aprobar/${id}`, {});
  }
  rejectDocument(id: number, motivo: string): Observable<string> {
    return this.send('put', `/Documento/Rechazar/${id}`, { motivo });
  }
  adminSummary(): Observable<AdminSummary> {
    return this.get<AdminSummary>('/Admin/Resumen');
  }
  adminAdvertisers(search = '', status: AdvertiserStatus | '' = ''): Observable<AdminAdvertiser[]> {
    const query = `?buscar=${encodeURIComponent(search)}&estado=${encodeURIComponent(status)}`;
    return this.get<AdminAdvertiser[]>(`/Admin/Anunciantes${query}`);
  }
  adminAdvertiser(id: number): Observable<AdminAdvertiserDetail> {
    return this.get<AdminAdvertiserDetail>(`/Admin/Anunciantes/${id}`);
  }
  suspendAdvertiser(id: number, motivo: string): Observable<string> {
    return this.send('put', `/Admin/Anunciantes/${id}/Suspender`, { motivo });
  }
  reactivateAdvertiser(id: number): Observable<string> {
    return this.send('put', `/Admin/Anunciantes/${id}/Reactivar`, {});
  }
  /** Moderation: takes down any listing, with a reason. */
  removeListing(id: number, motivo: string): Observable<string> {
    return this.send('put', `/Admin/Propiedades/${id}/Retirar`, { motivo });
  }

  // ----- helpers -----
  private get<T>(path: string): Observable<T> {
    return this.http.get<ApiResponse<T>>(`${this.api}${path}`).pipe(
      map((r) => r.valor as T),
      catchError((e: HttpErrorResponse) => throwError(() => this.error(e))),
    );
  }

  private send(method: 'post' | 'put' | 'delete', path: string, body?: unknown): Observable<string> {
    return this.http.request<ApiResponse<unknown>>(method, `${this.api}${path}`, { body }).pipe(
      map((r) => {
        if (!r.esCorrecto) throw new Error(r.mensaje ?? 'Operación rechazada');
        return r.mensaje ?? 'Listo';
      }),
      catchError((e) => throwError(() => (e instanceof HttpErrorResponse ? this.error(e) : e))),
    );
  }

  private error(e: HttpErrorResponse): Error {
    if (e.status === 0) return new Error('No hay conexión con el servidor.');
    if (e.status === 403) return new Error('No tenés permiso para esta acción.');
    return new Error((e.error as ApiResponse<unknown> | null)?.mensaje ?? 'Ocurrió un error inesperado.');
  }
}
