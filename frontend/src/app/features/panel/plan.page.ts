import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { catchError, of } from 'rxjs';
import { MarketplaceService } from '../../core/marketplace.service';
import { AdvertiserProfile, Subscription } from '../../core/panel.models';
import { PanelService } from '../../core/panel.service';

@Component({
  selector: 'app-plan-page',
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
    <h1>Mi plan</h1>
    @if (profile(); as p) {
      <p>Plan actual: <strong>{{ p.plan.nombre }}</strong>
        @if (p.planVence) { (vence el {{ p.planVence | date: 'dd/MM/yyyy' }}) }
      </p>
    }

    <div class="plans">
      @for (plan of paidPlans(); track plan.id) {
        <label class="plan" [class.selected]="selected() === plan.id">
          <input type="radio" name="plan" [value]="plan.id" [ngModel]="selected()" (ngModelChange)="selected.set($event)" />
          <strong>{{ plan.nombre }}</strong>
          <span class="price">Bs {{ plan.precioMensualBs | number: '1.0-0' }} / 30 días</span>
          <span class="muted">{{ plan.maxPublicaciones }} publicaciones · {{ plan.maxDestacadas }} destacadas</span>
        </label>
      }
    </div>

    @if (profile()?.tieneSolicitudPendiente) {
      <p class="alert warn">Tenés un pago en revisión. Te avisamos cuando se confirme y se emita la factura.</p>
    } @else if (selected()) {
      <form class="box" (ngSubmit)="request()">
        <h2>Pagar</h2>
        <p class="instructions">{{ instructions() }}</p>
        <div class="row">
          <label>Método
            <select name="metodo" [(ngModel)]="method"><option value="QR">QR</option><option value="Transferencia">Transferencia</option></select>
          </label>
          <label>N.º de comprobante <input name="ref" [(ngModel)]="reference" required minlength="4" /></label>
        </div>
        <p class="muted small">La factura se emite a nombre y NIT de tu cuenta{{ profile()?.nit ? ' (NIT ' + profile()!.nit + ')' : ' (sin NIT: se factura a tu nombre y CI)' }}.</p>
        @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
        <button class="btn" type="submit" [disabled]="busy()">Informar pago</button>
      </form>
    }
    @if (success()) { <p class="alert ok" role="status">{{ success() }}</p> }

    <h2>Historial</h2>
    @for (s of history(); track s.id) {
      <p class="hist">
        <strong>{{ s.plan }}</strong> · Bs {{ s.montoBs | number: '1.0-0' }} · {{ s.fechaSolicitud | date: 'dd/MM/yyyy' }}
        · <span class="tag">{{ s.estado }}</span>
        @if (s.numeroFactura) { · Factura {{ s.numeroFactura }} }
        @if (s.observacion) { · {{ s.observacion }} }
      </p>
    } @empty {
      <p class="muted">Sin pagos registrados.</p>
    }
  `,
  styles: `
    .plans { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 12px; margin: 16px 0; }
    .plan { display: grid; gap: 4px; padding: 14px; background: var(--surface); border: 1px solid var(--border); border-radius: 12px; cursor: pointer; }
    .plan.selected { border: 2px solid var(--brand); }
    .price { color: var(--brand); font-weight: 700; }
    .instructions { white-space: pre-line; background: var(--brand-soft); padding: 10px 12px; border-radius: 8px; }
    .small { font-size: 13px; }
    .hist { margin: 4px 0; }
    .tag { font-size: 12px; padding: 2px 8px; border-radius: 999px; background: var(--brand-soft); color: var(--brand); }
  `,
})
export class PlanPage {
  private readonly panel = inject(PanelService);
  private readonly allPlans = toSignal(inject(MarketplaceService).getPlans(), { initialValue: [] });

  protected readonly paidPlans = computed(() => this.allPlans().filter((p) => p.precioMensualBs > 0));
  protected readonly profile = signal<AdvertiserProfile | undefined>(undefined);
  protected readonly history = signal<Subscription[]>([]);
  protected readonly instructions = toSignal(this.panel.paymentInstructions().pipe(catchError(() => of(''))), { initialValue: '' });
  protected readonly selected = signal<number | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly success = signal('');
  protected method = 'QR';
  protected reference = '';

  constructor() {
    this.load();
  }

  protected request(): void {
    const id = this.selected();
    if (!id || this.reference.trim().length < 4) {
      this.error.set('Ingresá el número de comprobante.');
      return;
    }
    this.busy.set(true);
    this.error.set('');
    this.panel.requestPlan(id, this.method, this.reference.trim()).subscribe({
      next: (m) => {
        this.success.set(m);
        this.busy.set(false);
        this.reference = '';
        this.selected.set(null);
        this.load();
      },
      error: (e: Error) => {
        this.error.set(e.message);
        this.busy.set(false);
      },
    });
  }

  private load(): void {
    this.panel.profile().subscribe({ next: (p) => this.profile.set(p), error: () => undefined });
    this.panel.mySubscriptions().subscribe({ next: (s) => this.history.set(s), error: () => undefined });
  }
}
