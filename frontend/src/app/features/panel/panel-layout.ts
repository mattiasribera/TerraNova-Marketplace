import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-panel-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <div class="container section panel">
      <nav class="side" aria-label="Panel">
        <p class="who">{{ auth.session()?.userName }} <small>{{ auth.role() }}</small></p>
        @if (isAdvertiser()) {
          <a routerLink="/panel" [routerLinkActiveOptions]="{ exact: true }" routerLinkActive="active">Resumen</a>
          <a routerLink="/panel/propiedades" routerLinkActive="active">Mis propiedades</a>
        }
        <a routerLink="/panel/consultas" routerLinkActive="active">Consultas</a>
        @if (isAdvertiser()) {
          <a routerLink="/panel/plan" routerLinkActive="active">Mi plan</a>
        }
        @if (auth.role() === 'Admin') {
          <span class="group">Administración</span>
          <a routerLink="/panel/admin" [routerLinkActiveOptions]="{ exact: true }" routerLinkActive="active">Resumen</a>
          <a routerLink="/panel/admin/anunciantes" routerLinkActive="active">Anunciantes</a>
          <a routerLink="/panel/admin/documentos" routerLinkActive="active">Documentos</a>
          <a routerLink="/panel/admin/verificaciones" routerLinkActive="active">Verificaciones</a>
          <a routerLink="/panel/admin/pagos" routerLinkActive="active">Pagos y facturas</a>
        }
        <button type="button" class="link logout" (click)="auth.logout()">Cerrar sesión</button>
      </nav>
      <section class="content">
        <router-outlet />
      </section>
    </div>
  `,
  styles: `
    .panel { display: grid; grid-template-columns: 220px minmax(0, 1fr); gap: 24px; align-items: start; }
    .side { display: flex; flex-direction: column; gap: 4px; background: var(--surface); border: 1px solid var(--border); border-radius: 12px; padding: 12px; position: sticky; top: 80px; }
    .side a { padding: 8px 10px; border-radius: 8px; color: var(--text); text-decoration: none; }
    .side a.active { background: var(--brand-soft); color: var(--brand); font-weight: 600; }
    .who { margin: 4px 10px 8px; font-weight: 600; word-break: break-all; }
    .content { min-width: 0; }
    .who small { display: block; color: var(--muted); font-weight: 400; }
    .group { margin: 12px 10px 2px; font-size: 12px; text-transform: uppercase; color: var(--muted); }
    .logout { margin-top: 12px; text-align: left; padding: 8px 10px; }
    @media (max-width: 760px) {
      .panel { grid-template-columns: minmax(0, 1fr); }
      .side { position: static; flex-direction: row; flex-wrap: wrap; }
      .who, .group { width: 100%; }
    }
  `,
})
export class PanelLayout {
  protected readonly auth = inject(AuthService);
  protected readonly isAdvertiser = computed(() => this.auth.role() === 'Anunciante');
}
