import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PendingAdvertiser, Subscription } from '../../core/panel.models';
import { PanelService } from '../../core/panel.service';

@Component({
  selector: 'app-verifications-page',
  imports: [DatePipe],
  template: `
    <h1>Verificación de anunciantes</h1>
    <p class="muted">Confirmá la identidad (CI) y el NIT antes de aprobar: llamá al anunciante y consultá el padrón del SIN.
      Hasta que no apruebes, sus avisos no son públicos.</p>
    @if (message()) { <p class="info" role="status">{{ message() }}</p> }
    @for (a of pending(); track a.idTrabajador) {
      <article class="box item">
        <strong>{{ a.nombreCompleto }}</strong>
        <span>CI {{ a.ci }} · NIT {{ a.nit || 'no informado' }} · {{ a.telefono }} · {{ a.email }}</span>
        <span class="muted">Registrado el {{ a.fechaRegistro | date: 'dd/MM/yyyy' }} · {{ a.propiedades }} propiedades cargadas</span>
        @if (a.observacionVerificacion) { <span class="muted">Observación anterior: {{ a.observacionVerificacion }}</span> }
        <div class="actions">
          <button class="btn small" (click)="approve(a)">Verificar</button>
          <button class="btn outline small" (click)="observe(a)">Observar</button>
        </div>
      </article>
    } @empty {
      <p>No hay anunciantes pendientes.</p>
    }
  `,
  styles: `.item { margin-bottom: 10px; gap: 4px; } .actions { display: flex; gap: 8px; margin-top: 6px; }`,
})
export class VerificationsPage {
  private readonly panel = inject(PanelService);
  protected readonly pending = signal<PendingAdvertiser[]>([]);
  protected readonly message = signal('');

  constructor() {
    this.load();
  }

  protected approve(a: PendingAdvertiser): void {
    if (!confirm(`¿Confirmás que verificaste la identidad de ${a.nombreCompleto}?`)) return;
    this.panel.verifyAdvertiser(a.idTrabajador).subscribe({ next: (m) => this.done(m), error: (e: Error) => this.message.set(e.message) });
  }

  protected observe(a: PendingAdvertiser): void {
    const reason = prompt('Motivo (lo verá el anunciante):');
    if (!reason?.trim()) return;
    this.panel.observeAdvertiser(a.idTrabajador, reason.trim()).subscribe({ next: (m) => this.done(m), error: (e: Error) => this.message.set(e.message) });
  }

  private done(message: string): void {
    this.message.set(message);
    this.load();
  }

  private load(): void {
    this.panel.pendingAdvertisers().subscribe({ next: (list) => this.pending.set(list), error: (e: Error) => this.message.set(e.message) });
  }
}

@Component({
  selector: 'app-payments-page',
  imports: [DatePipe, DecimalPipe, FormsModule],
  template: `
    <div class="head">
      <h1>Pagos y facturas</h1>
      <select [(ngModel)]="status" (ngModelChange)="load()" aria-label="Estado">
        <option value="Pendiente">Pendientes</option>
        <option value="Activa">Activas</option>
        <option value="Rechazada">Rechazadas</option>
        <option value="">Todas</option>
      </select>
    </div>
    <p class="muted">Antes de aprobar, verificá que el depósito llegó a la cuenta y emití la factura en el SIN; luego registrá su número.</p>
    @if (message()) { <p class="info" role="status">{{ message() }}</p> }
    <div class="table-wrap">
      <table>
        <thead><tr><th>Fecha</th><th>Anunciante</th><th>Plan</th><th>Monto</th><th>Pago</th><th>Estado</th><th></th></tr></thead>
        <tbody>
          @for (s of subscriptions(); track s.id) {
            <tr>
              <td>{{ s.fechaSolicitud | date: 'dd/MM/yy' }}</td>
              <td>{{ s.anunciante }}<br /><small class="muted">NIT {{ s.nitAnunciante || '-' }}</small></td>
              <td>{{ s.plan }}</td>
              <td>Bs {{ s.montoBs | number: '1.0-0' }}</td>
              <td>{{ s.metodoPago }}<br /><small class="muted">{{ s.referenciaPago }}</small></td>
              <td>{{ s.estado }}
                @if (s.numeroFactura) { <br /><small>Fact. {{ s.numeroFactura }}</small> }
                @if (s.fechaFin) { <br /><small>hasta {{ s.fechaFin | date: 'dd/MM/yy' }}</small> }
              </td>
              <td class="actions">
                @if (s.estado === 'Pendiente') {
                  <button class="btn small" (click)="approve(s)">Aprobar</button>
                  <button class="btn outline small" (click)="reject(s)">Rechazar</button>
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="7" class="muted">Sin registros.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: `
    .head { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 12px; }
    .head select { max-width: 180px; }
    .table-wrap { overflow-x: auto; background: var(--surface); border: 1px solid var(--border); border-radius: 12px; }
    table { width: 100%; border-collapse: collapse; font-size: 14px; }
    th, td { text-align: left; padding: 10px; border-bottom: 1px solid var(--border); vertical-align: top; }
    .actions { display: flex; gap: 6px; flex-wrap: wrap; }
  `,
})
export class PaymentsPage {
  private readonly panel = inject(PanelService);
  protected status = 'Pendiente';
  protected readonly subscriptions = signal<Subscription[]>([]);
  protected readonly message = signal('');

  constructor() {
    this.load();
  }

  protected load(): void {
    this.panel.subscriptions(this.status || undefined).subscribe({
      next: (list) => this.subscriptions.set(list),
      error: (e: Error) => this.message.set(e.message),
    });
  }

  protected approve(s: Subscription): void {
    const invoice = prompt(`Número de factura emitida a ${s.anunciante} por Bs ${s.montoBs}:`);
    if (!invoice?.trim()) return;
    this.panel.approvePayment(s.id, invoice.trim()).subscribe({ next: (m) => this.done(m), error: (e: Error) => this.message.set(e.message) });
  }

  protected reject(s: Subscription): void {
    const reason = prompt('Motivo del rechazo (lo verá el anunciante):');
    if (!reason?.trim()) return;
    this.panel.rejectPayment(s.id, reason.trim()).subscribe({ next: (m) => this.done(m), error: (e: Error) => this.message.set(e.message) });
  }

  private done(message: string): void {
    this.message.set(message);
    this.load();
  }
}
