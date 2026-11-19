import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AdminSummary } from '../../../core/panel.models';
import { PanelService } from '../../../core/panel.service';

@Component({
  selector: 'app-admin-summary-page',
  imports: [DecimalPipe, RouterLink],
  template: `
    <h1>Resumen</h1>
    @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
    @if (summary(); as s) {
      <h2>Para atender</h2>
      <div class="tiles">
        <a class="tile" [class.hot]="s.anunciantesPendientes > 0" routerLink="/panel/admin/verificaciones">
          <strong>{{ s.anunciantesPendientes }}</strong><span>Anunciantes por verificar</span>
        </a>
        <a class="tile" [class.hot]="s.documentosPendientes > 0" routerLink="/panel/admin/documentos">
          <strong>{{ s.documentosPendientes }}</strong><span>Documentos por revisar</span>
        </a>
        <a class="tile" [class.hot]="s.pagosPendientes > 0" routerLink="/panel/admin/pagos">
          <strong>{{ s.pagosPendientes }}</strong><span>Pagos por aprobar</span>
        </a>
      </div>

      <h2>Marketplace</h2>
      <div class="tiles">
        <a class="tile" routerLink="/panel/admin/anunciantes">
          <strong>{{ s.anunciantes }}</strong><span>Anunciantes registrados</span>
        </a>
        <a class="tile" routerLink="/panel/admin/anunciantes" [queryParams]="{ estado: 'Suspendido' }">
          <strong>{{ s.anunciantesSuspendidos }}</strong><span>Cuentas suspendidas</span>
        </a>
        <div class="tile">
          <strong>{{ s.propiedadesPublicadas }}</strong><span>Propiedades publicadas</span>
        </div>
        <div class="tile">
          <strong>{{ s.propiedadesOcultas }}</strong><span>Propiedades ocultas (anunciante sin verificar o suspendido)</span>
        </div>
        <a class="tile" routerLink="/panel/consultas">
          <strong>{{ s.consultasMes }}</strong><span>Consultas este mes</span>
        </a>
      </div>

      <h2>Ingresos</h2>
      <div class="tiles">
        <a class="tile" routerLink="/panel/admin/pagos">
          <strong>Bs {{ s.ingresosMesBs | number: '1.0-0' }}</strong><span>Ingresos del mes</span>
        </a>
        <a class="tile" routerLink="/panel/admin/pagos">
          <strong>{{ s.suscripcionesActivas }}</strong><span>Suscripciones activas</span>
        </a>
      </div>
    } @else if (!error()) {
      <p class="muted">Cargando...</p>
    }
  `,
  styles: `
    h2 { font-size: 16px; margin: 20px 0 8px; color: var(--muted); }
    .tiles { display: grid; grid-template-columns: repeat(auto-fill, minmax(min(180px, 100%), 1fr)); gap: 12px; }
    .tile {
      display: grid; gap: 4px; padding: 16px; border-radius: 12px; min-width: 0;
      background: var(--surface); border: 1px solid var(--border); color: var(--text); text-decoration: none;
    }
    a.tile:hover { border-color: var(--brand); }
    .tile strong { font-size: 26px; color: var(--brand); overflow-wrap: anywhere; }
    .tile span { font-size: 14px; color: var(--muted); }
    .tile.hot { border-color: var(--accent); background: #fffaf0; }
  `,
})
export class AdminSummaryPage {
  private readonly panel = inject(PanelService);
  protected readonly summary = signal<AdminSummary | null>(null);
  protected readonly error = signal('');

  constructor() {
    this.panel.adminSummary().subscribe({
      next: (s) => this.summary.set(s),
      error: (e: Error) => this.error.set(e.message),
    });
  }
}
