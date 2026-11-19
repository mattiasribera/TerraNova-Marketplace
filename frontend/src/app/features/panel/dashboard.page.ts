import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, of } from 'rxjs';
import { PanelService } from '../../core/panel.service';
import { MyVerificationPanel } from './my-verification';

@Component({
  selector: 'app-dashboard-page',
  imports: [RouterLink, DatePipe, MyVerificationPanel],
  template: `
    <h1>Resumen</h1>
    @if (profile(); as p) {
      @if (!p.verificado) {
        <div class="alert warn">
          <strong>Cuenta en revisión.</strong> Tus propiedades se publicarán cuando completemos tu verificación (abajo ves cada paso).
          @if (p.observacionVerificacion) { <p>Observación del administrador: {{ p.observacionVerificacion }}</p> }
        </div>
      } @else {
        <div class="alert ok">Cuenta verificada: tus propiedades activas son públicas.</div>
      }

      <div class="stats">
        <div class="stat"><span>Plan</span><strong>{{ p.plan.nombre }}</strong>
          <small>{{ p.planVence ? 'Vence el ' + (p.planVence | date: 'dd/MM/yyyy') : 'Sin vencimiento' }}</small></div>
        <div class="stat"><span>Publicaciones activas</span><strong>{{ p.publicacionesUsadas }} / {{ p.plan.maxPublicaciones }}</strong></div>
        <div class="stat"><span>Destacadas</span><strong>{{ p.destacadasUsadas }} / {{ p.plan.maxDestacadas }}</strong></div>
      </div>

      <div class="actions">
        <a class="btn" routerLink="/panel/propiedades/nueva">Publicar propiedad</a>
        <a class="btn outline" routerLink="/panel/consultas">Ver consultas</a>
        @if (p.publicacionesUsadas >= p.plan.maxPublicaciones) {
          <a class="btn outline" routerLink="/panel/plan">Mejorar plan</a>
        }
      </div>

      <app-my-verification [phone]="p.telefono" />

      <h2>Mis datos</h2>
      <p>{{ p.nombre }} {{ p.apellido }} · CI {{ p.ci }} · NIT {{ p.nit || 'no informado' }}<br />{{ p.telefono }} · {{ p.email }}</p>
      <p class="muted small">Para facturar tus alquileres necesitás NIT. Ver la <a routerLink="/legal/impuestos">guía de impuestos</a>.</p>
    } @else if (failed()) {
      <p class="error">No se pudo cargar tu perfil.</p>
    } @else {
      <p class="muted">Cargando...</p>
    }
  `,
  styles: `
    .stats { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 12px; margin: 16px 0; }
    .stat { display: grid; gap: 2px; padding: 14px 16px; background: var(--surface); border: 1px solid var(--border); border-radius: 12px; }
    .stat span, .stat small { color: var(--muted); font-size: 13px; }
    .stat strong { font-size: 22px; }
    .actions { display: flex; flex-wrap: wrap; gap: 8px; }
    .small { font-size: 13px; }
  `,
})
export class DashboardPage {
  private readonly panel = inject(PanelService);
  protected failed = () => this.profile() === null;
  protected readonly profile = toSignal(this.panel.profile().pipe(catchError(() => of(null))));
}
