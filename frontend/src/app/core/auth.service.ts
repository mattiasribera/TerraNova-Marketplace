import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, PLATFORM_ID, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { catchError, map, Observable, tap, throwError } from 'rxjs';
import { API_URL } from './api.config';
import { ApiResponse } from './models';
import { LoginResult, Registration, Session } from './panel.models';

const STORAGE_KEY = 'terranova.session';

/** Accounts behind the one-click buttons of the public demo (api/Demo/Ingresar). */
export type DemoRole = 'Anunciante' | 'Agente' | 'Admin';

/** Reads the "exp" claim (seconds) of a JWT without validating it; the API is the one that validates. */
function tokenExpiry(token: string): number {
  try {
    const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
    return Number(payload.exp) * 1000;
  } catch {
    return 0;
  }
}

function apiError(e: HttpErrorResponse, fallback: string): Error {
  if (e.status === 429) return new Error('Demasiados intentos. Probá de nuevo más tarde.');
  return new Error((e.error as ApiResponse<unknown> | null)?.mensaje ?? fallback);
}

/**
 * Session of the web panel. The token lives in localStorage (browser only) and is never
 * read during server-side rendering, so the panel pages are rendered on the client.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly baseUrl = inject(API_URL);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  private readonly state = signal<Session | null>(this.restore());

  readonly session = this.state.asReadonly();
  readonly isLoggedIn = computed(() => this.state() !== null);
  readonly role = computed(() => this.state()?.role ?? null);

  login(userName: string, password: string): Observable<Session> {
    return this.signIn(
      this.http.post<ApiResponse<LoginResult>>(`${this.baseUrl}/api/Usuario/Login`, { nombreUsuario: userName, contrasena: password }),
    );
  }

  /** Public demo: signs in as the demo account of that role, no password. */
  loginDemo(role: DemoRole): Observable<Session> {
    return this.signIn(this.http.post<ApiResponse<LoginResult>>(`${this.baseUrl}/api/Demo/Ingresar`, null, { params: { rol: role } }));
  }

  private signIn(request: Observable<ApiResponse<LoginResult>>): Observable<Session> {
    return request.pipe(
      map((r) => {
        if (!r.esCorrecto || !r.valor) throw new Error(r.mensaje ?? 'Usuario o contraseña incorrectos');
        return this.start(r.valor);
      }),
      catchError((e) => throwError(() => (e instanceof HttpErrorResponse ? apiError(e, 'No se pudo iniciar sesión') : e))),
    );
  }

  register(data: Registration): Observable<string> {
    return this.http.post<ApiResponse<LoginResult>>(`${this.baseUrl}/api/Cuenta/Registro`, data).pipe(
      tap((r) => r.valor && this.start(r.valor)),
      map((r) => r.mensaje ?? 'Cuenta creada'),
      catchError((e: HttpErrorResponse) => throwError(() => apiError(e, 'No se pudo crear la cuenta'))),
    );
  }

  logout(redirect = true): void {
    this.state.set(null);
    if (this.isBrowser) localStorage.removeItem(STORAGE_KEY);
    if (redirect) this.router.navigate(['/ingresar']);
  }

  private start(result: LoginResult): Session {
    const session: Session = {
      token: result.token,
      userName: result.nombreUsuario,
      role: result.rol,
      expiresAt: tokenExpiry(result.token),
    };
    this.state.set(session);
    if (this.isBrowser) localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    return session;
  }

  private restore(): Session | null {
    if (!this.isBrowser) return null;
    try {
      const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null') as Session | null;
      if (saved && saved.expiresAt > Date.now()) return saved;
      localStorage.removeItem(STORAGE_KEY);
    } catch {
      /* corrupted or blocked storage: start logged out */
    }
    return null;
  }
}
