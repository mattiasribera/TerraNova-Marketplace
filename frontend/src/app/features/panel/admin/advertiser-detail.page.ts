import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AdminAdvertiserDetail, advertiserStatus, Listing, planName } from '../../../core/panel.models';
import { PanelService } from '../../../core/panel.service';
import { PricePipe } from '../../../shared/price.pipe';
import { DocumentReviewList } from './document-review-list';
import { VerificationProcedurePanel } from './verification-procedure';

type Tab = 'verificacion' | 'propiedades' | 'documentos' | 'pagos';

@Component({
  selector: 'app-admin-advertiser-detail-page',
  imports: [DatePipe, DecimalPipe, RouterLink, PricePipe, DocumentReviewList, VerificationProcedurePanel],
  template: `
    <a routerLink="/panel/admin/anunciantes">&larr; Anunciantes</a>
    @if (message()) { <p class="info" role="status">{{ message() }}</p> }

    @if (advertiser(); as a) {
      <div class="head">
        <h1>{{ a.nombreCompleto }}</h1>
        <span class="tag" [class.ok]="state(a) === 'Verificado'" [class.warn]="state(a) === 'Pendiente'" [class.bad]="state(a) === 'Suspendido'">{{ state(a) }}</span>
      </div>

      <section class="box">
        <dl class="data">
          <div><dt>CI</dt><dd>{{ a.ci }}</dd></div>
          <div><dt>NIT</dt><dd>{{ a.nit || 'No informado' }}</dd></div>
          <div><dt>Teléfono</dt><dd>{{ a.telefono }}</dd></div>
          <div><dt>Email</dt><dd>{{ a.email }}</dd></div>
          <div><dt>Plan</dt><dd>{{ plan(a) }} @if (a.planVence) { <small class="muted">(vence {{ a.planVence | date: 'dd/MM/yyyy' }})</small> }</dd></div>
          <div><dt>Registrado</dt><dd>{{ a.fechaRegistro | date: 'dd/MM/yyyy' }}</dd></div>
          <div><dt>Propiedades activas</dt><dd>{{ a.propiedadesActivas }}</dd></div>
          <div><dt>Documentos pendientes</dt><dd>{{ a.documentosPendientes }}</dd></div>
        </dl>
        @if (a.observacionVerificacion) {
          <p class="alert warn">Observación: {{ a.observacionVerificacion }}</p>
        }
        <div class="actions">
          @if (!a.verificado && a.activo) {
            <button type="button" class="btn small" (click)="tab.set('verificacion')">Ver procedimiento de verificación</button>
          }
          @if (a.activo) {
            <button type="button" class="btn outline small danger" (click)="suspend(a)">Suspender cuenta</button>
          } @else {
            <button type="button" class="btn small" (click)="reactivate(a)">Reactivar cuenta</button>
          }
        </div>
      </section>

      <div class="tabs" role="tablist">
        <button type="button" role="tab" [attr.aria-selected]="tab() === 'verificacion'" [class.active]="tab() === 'verificacion'" (click)="tab.set('verificacion')">
          Verificación
        </button>
        <button type="button" role="tab" [attr.aria-selected]="tab() === 'propiedades'" [class.active]="tab() === 'propiedades'" (click)="tab.set('propiedades')">
          Propiedades ({{ a.propiedades.length }})
        </button>
        <button type="button" role="tab" [attr.aria-selected]="tab() === 'documentos'" [class.active]="tab() === 'documentos'" (click)="tab.set('documentos')">
          Documentos ({{ a.documentos.length }})
        </button>
        <button type="button" role="tab" [attr.aria-selected]="tab() === 'pagos'" [class.active]="tab() === 'pagos'" (click)="tab.set('pagos')">
          Pagos ({{ a.suscripciones.length }})
        </button>
      </div>

      @switch (tab()) {
        @case ('verificacion') {
          <app-verification-procedure
            [advertiserId]="a.idTrabajador"
            [refresh]="refresh()"
            (changed)="load()"
            (openDocuments)="tab.set('documentos')" />
        }
        @case ('propiedades') {
          <div class="table-wrap">
            <table>
              <thead><tr><th>Propiedad</th><th>Precio</th><th>Estado</th><th></th></tr></thead>
              <tbody>
                @for (l of a.propiedades; track l.id) {
                  <tr>
                    <td>
                      <a [routerLink]="['/propiedad', l.id]" target="_blank">{{ l.titulo }}</a><br />
                      <small class="muted">{{ l.tipo }} · {{ l.zona }}</small>
                    </td>
                    <td>{{ l.precio | price: l.tipoOperacion }}</td>
                    <td>
                      <span class="tag" [class.off]="l.estado === 'Retirada' || l.estado === 'Vendida'">{{ l.estado }}</span>
                      @if (l.destacada) { <span class="tag warn">Destacada</span> }
                      @if (l.documentacionVerificada) { <span class="tag ok">Papeles verificados</span> }
                      @if (l.documentosPendientes) { <span class="tag warn">{{ l.documentosPendientes }} en revisión</span> }
                    </td>
                    <td>
                      @if (l.estado !== 'Retirada') {
                        <button type="button" class="btn outline small" (click)="removeListing(l)">Retirar</button>
                      }
                    </td>
                  </tr>
                } @empty {
                  <tr><td colspan="4" class="muted">No cargó propiedades.</td></tr>
                }
              </tbody>
            </table>
          </div>
        }
        @case ('documentos') {
          <app-document-review-list
            [documents]="a.documentos"
            [showAdvertiser]="false"
            emptyText="No subió documentos."
            (changed)="done($event)"
            (failed)="message.set($event)" />
        }
        @case ('pagos') {
          <div class="table-wrap">
            <table>
              <thead><tr><th>Fecha</th><th>Plan</th><th>Monto</th><th>Pago</th><th>Estado</th></tr></thead>
              <tbody>
                @for (s of a.suscripciones; track s.id) {
                  <tr>
                    <td>{{ s.fechaSolicitud | date: 'dd/MM/yy' }}</td>
                    <td>{{ s.plan }}</td>
                    <td>Bs {{ s.montoBs | number: '1.0-0' }}</td>
                    <td>{{ s.metodoPago }}<br /><small class="muted">{{ s.referenciaPago }}</small></td>
                    <td>{{ s.estado }}
                      @if (s.numeroFactura) { <br /><small>Fact. {{ s.numeroFactura }}</small> }
                      @if (s.fechaFin) { <br /><small>hasta {{ s.fechaFin | date: 'dd/MM/yy' }}</small> }
                      @if (s.observacion) { <br /><small class="muted">{{ s.observacion }}</small> }
                    </td>
                  </tr>
                } @empty {
                  <tr><td colspan="5" class="muted">Sin pagos registrados.</td></tr>
                }
              </tbody>
            </table>
          </div>
          <p><a routerLink="/panel/admin/pagos">Ir a Pagos y facturas</a></p>
        }
      }
    } @else if (!message()) {
      <p class="muted">Cargando...</p>
    }
  `,
  styles: `
    .head { display: flex; flex-wrap: wrap; align-items: center; gap: 12px; }
    .head h1 { margin: 12px 0; overflow-wrap: anywhere; }
    .data { display: grid; grid-template-columns: repeat(auto-fill, minmax(min(200px, 100%), 1fr)); gap: 10px; margin: 0; }
    dt { font-size: 12px; color: var(--muted); }
    dd { margin: 2px 0 0; font-weight: 600; overflow-wrap: anywhere; }
    .actions { display: flex; flex-wrap: wrap; gap: 8px; }
    .danger { border-color: #b3261e; color: #b3261e; }
    .tabs { display: flex; flex-wrap: wrap; gap: 4px; margin: 20px 0 12px; border-bottom: 1px solid var(--border); }
    .tabs button {
      padding: 8px 14px; border: none; border-bottom: 2px solid transparent; background: none;
      font: inherit; color: var(--muted); cursor: pointer;
    }
    .tabs button.active { color: var(--brand); border-bottom-color: var(--brand); font-weight: 600; }
    table { min-width: 560px; }
  `,
})
export class AdminAdvertiserDetailPage implements OnInit {
  /** Route param ":id" (bound with withComponentInputBinding). */
  readonly id = input.required<string>();

  private readonly panel = inject(PanelService);
  protected readonly advertiser = signal<AdminAdvertiserDetail | null>(null);
  protected readonly tab = signal<Tab>('verificacion');
  protected readonly message = signal('');
  /** Bumped after header actions (suspend, reactivate, ...) so the procedure reloads its history. */
  protected readonly refresh = signal(0);
  protected readonly state = advertiserStatus;
  protected readonly plan = (a: AdminAdvertiserDetail) => planName(a.plan);

  ngOnInit(): void {
    this.load();
  }

  protected suspend(a: AdminAdvertiserDetail): void {
    const reason = prompt(`Motivo de la suspensión de ${a.nombreCompleto} (sus avisos dejan de mostrarse):`);
    if (!reason?.trim()) return;
    this.panel.suspendAdvertiser(a.idTrabajador, reason.trim()).subscribe({ next: (m) => this.done(m), error: (e: Error) => this.message.set(e.message) });
  }

  protected reactivate(a: AdminAdvertiserDetail): void {
    if (!confirm(`¿Reactivar la cuenta de ${a.nombreCompleto}?`)) return;
    this.panel.reactivateAdvertiser(a.idTrabajador).subscribe({ next: (m) => this.done(m), error: (e: Error) => this.message.set(e.message) });
  }

  protected removeListing(l: Listing): void {
    const reason = prompt(`Motivo para retirar "${l.titulo}" (lo verá el anunciante):`);
    if (!reason?.trim()) return;
    this.panel.removeListing(l.id, reason.trim()).subscribe({ next: (m) => this.done(m), error: (e: Error) => this.message.set(e.message) });
  }

  protected done(message: string): void {
    this.message.set(message);
    this.refresh.update((n) => n + 1);
    this.load();
  }

  protected load(): void {
    this.panel.adminAdvertiser(Number(this.id())).subscribe({
      next: (a) => {
        if (!a) {
          this.message.set('No se encontró el anunciante.');
          return;
        }
        this.advertiser.set({ ...a, propiedades: a.propiedades ?? [], documentos: a.documentos ?? [], suscripciones: a.suscripciones ?? [] });
      },
      error: (e: Error) => this.message.set(e.message),
    });
  }
}
