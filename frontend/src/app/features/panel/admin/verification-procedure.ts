import { DatePipe } from '@angular/common';
import { Component, computed, effect, inject, input, output, signal, untracked } from '@angular/core';
import { VerificationProcedure, VerificationStep } from '../../../core/panel.models';
import { PanelService } from '../../../core/panel.service';
import { DocumentReviewList } from './document-review-list';

type StepAction = 'Cumplido' | 'Observado' | 'Pendiente';

const STATUS_LABELS: Record<VerificationStep['estado'], string> = {
  Pendiente: 'Pendiente',
  Cumplido: 'Cumplido',
  Observado: 'Observado',
  NoAplica: 'No aplica',
};

/**
 * Admin view of the verification procedure of one advertiser: ordered steps with
 * evidence, identity documents, the final approval (only when every mandatory
 * step is fulfilled) and the audit history.
 */
@Component({
  selector: 'app-verification-procedure',
  imports: [DatePipe, DocumentReviewList],
  template: `
    @if (message()) { <p class="info" role="status">{{ message() }}</p> }
    @if (error()) { <p class="error" role="alert">{{ error() }}</p> }

    @if (procedure(); as p) {
      <ol class="steps">
        @for (s of p.pasos; track s.codigo; let i = $index) {
          <li class="step" [class.done]="s.estado === 'Cumplido'" [class.bad]="s.estado === 'Observado'">
            <span class="num" aria-hidden="true">{{ i + 1 }}</span>
            <div class="body">
              <div class="row">
                <strong>{{ s.titulo }}</strong>
                <span class="tag" [class.ok]="s.estado === 'Cumplido'" [class.bad]="s.estado === 'Observado'"
                  [class.warn]="s.estado === 'Pendiente'" [class.off]="s.estado === 'NoAplica'">{{ statusLabel(s) }}</span>
                @if (s.automatico) { <small class="muted">Automático</small> }
                @if (!s.obligatorio) { <small class="muted">Opcional</small> }
              </div>
              <p class="muted desc">{{ s.descripcion }}</p>
              @if (s.nota) { <p class="note" [class.bad-note]="s.estado === 'Observado'">{{ s.nota }}</p> }
              @if (s.revisadoPor || s.fecha) {
                <small class="muted">
                  @if (s.revisadoPor) { {{ s.revisadoPor }} }
                  @if (s.fecha) { · {{ s.fecha | date: 'dd/MM/yy HH:mm' }} }
                </small>
              }

              @if (s.automatico) {
                @switch (s.codigo) {
                  @case ('IDENTIDAD') {
                    <small class="hint">Se cumple al aprobar el CI anverso y reverso. <a href="#documentos-cuenta" (click)="scrollToDocuments($event)">Ver documentos de identidad</a></small>
                  }
                  @case ('TITULARIDAD') {
                    <small class="hint">Se cumple al aprobar un folio real de sus propiedades.
                      <button type="button" class="link" (click)="openDocuments.emit()">Ir a Documentos</button></small>
                  }
                }
              } @else if (s.estado !== 'NoAplica') {
                <div class="actions">
                  @if (s.estado !== 'Cumplido') {
                    <button type="button" class="btn small" [disabled]="busy()" (click)="setStep(s, 'Cumplido')">Marcar cumplido</button>
                  }
                  @if (s.estado !== 'Observado') {
                    <button type="button" class="btn outline small" [disabled]="busy()" (click)="setStep(s, 'Observado')">Observar</button>
                  }
                  @if (s.estado !== 'Pendiente') {
                    <button type="button" class="btn outline small" [disabled]="busy()" (click)="setStep(s, 'Pendiente')">Volver a pendiente</button>
                  }
                </div>
              }
            </div>
          </li>
        }
      </ol>

      <h2 id="documentos-cuenta">Documentos de identidad</h2>
      <app-document-review-list
        [documents]="p.documentosCuenta"
        [showAdvertiser]="false"
        emptyText="Todavía no subió las fotos de su CI."
        (changed)="done($event)"
        (failed)="error.set($event)" />

      <section class="box decision">
        @if (p.verificado) {
          <p class="alert ok">Cuenta verificada.</p>
        } @else {
          @if (!p.puedeAprobar && p.faltantes.length) {
            <div>
              <strong>Falta para verificar:</strong>
              <ul class="missing">
                @for (f of p.faltantes; track f) { <li>{{ f }}</li> }
              </ul>
            </div>
          }
          @if (p.observacionVerificacion) { <p class="alert warn">Observación actual: {{ p.observacionVerificacion }}</p> }
          <div class="actions">
            <button type="button" class="btn small" [disabled]="!p.puedeAprobar || busy() || !p.activo" (click)="verify(p)">Verificar cuenta</button>
            <button type="button" class="btn outline small" [disabled]="busy()" (click)="observe(p)">Observar</button>
          </div>
        }
      </section>

      <h2>Historial</h2>
      <ul class="history">
        @for (e of events(); track $index) {
          <li>
            <small class="muted">{{ e.fecha | date: 'dd/MM/yy HH:mm' }} · {{ e.usuario }}</small>
            <span><strong>{{ e.accion }}</strong>@if (e.detalle) { : {{ e.detalle }} }</span>
          </li>
        } @empty {
          <li class="muted">Sin acciones registradas.</li>
        }
      </ul>
    } @else if (!error()) {
      <p class="muted">Cargando procedimiento...</p>
    }
  `,
  styles: `
    .steps { list-style: none; margin: 0; padding: 0; display: grid; gap: 10px; }
    .step { display: flex; gap: 12px; padding: 14px; background: var(--surface); border: 1px solid var(--border); border-radius: 12px; }
    .step.done { border-color: var(--brand); }
    .step.bad { border-color: #b3261e; }
    .num {
      flex: none; display: grid; place-items: center; width: 28px; height: 28px; border-radius: 50%;
      background: var(--border); font-weight: 700; font-size: 14px;
    }
    .step.done .num { background: var(--brand); color: #fff; }
    .body { display: grid; gap: 6px; min-width: 0; flex: 1; }
    .row { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; }
    .desc, .note { margin: 0; overflow-wrap: anywhere; }
    .note { padding: 6px 10px; border-radius: 8px; background: var(--bg); font-size: 14px; }
    .note.bad-note { background: #fde7e5; color: #8c1d16; }
    .hint { color: var(--muted); }
    .link { padding: 0; border: none; background: none; font: inherit; color: var(--brand); text-decoration: underline; cursor: pointer; }
    .actions { display: flex; flex-wrap: wrap; gap: 8px; }
    h2 { margin: 24px 0 10px; font-size: 18px; }
    .decision { margin-top: 16px; }
    .decision .alert { margin: 0; }
    .missing { margin: 6px 0 0; padding-left: 20px; }
    .history { list-style: none; margin: 0; padding: 0; display: grid; gap: 6px; }
    .history li { display: grid; gap: 2px; padding: 8px 10px; border-left: 3px solid var(--border); overflow-wrap: anywhere; }
  `,
})
export class VerificationProcedurePanel {
  readonly advertiserId = input.required<number>();
  /** Any change of this value reloads the procedure (parent-side actions). */
  readonly refresh = input(0);
  /** Emitted after any change, so the parent can refresh its own data. */
  readonly changed = output<string>();
  /** Asks the parent to show its property documents tab (TITULARIDAD evidence). */
  readonly openDocuments = output<void>();

  private readonly panel = inject(PanelService);
  protected readonly procedure = signal<VerificationProcedure | null>(null);
  protected readonly busy = signal(false);
  protected readonly message = signal('');
  protected readonly error = signal('');
  protected readonly events = computed(() =>
    [...(this.procedure()?.eventos ?? [])].sort((a, b) => Date.parse(b.fecha) - Date.parse(a.fecha)),
  );

  constructor() {
    effect(() => {
      this.advertiserId();
      this.refresh();
      untracked(() => this.load());
    });
  }

  protected statusLabel(s: VerificationStep): string {
    return STATUS_LABELS[s.estado] ?? s.estado;
  }

  protected setStep(s: VerificationStep, estado: StepAction): void {
    let note: string | undefined;
    if (estado === 'Observado') {
      const value = prompt(`Qué falta en "${s.titulo}" (lo verá el anunciante):`);
      if (!value?.trim()) return;
      note = value.trim();
    } else if (estado === 'Cumplido') {
      const value = prompt(`Nota opcional para "${s.titulo}" (por ejemplo, cómo lo confirmaste):`, '');
      if (value === null) return;
      note = value.trim() || undefined;
    }
    this.run(this.panel.setVerificationStep(this.advertiserId(), s.codigo, estado, note));
  }

  protected verify(p: VerificationProcedure): void {
    if (!confirm(`¿Verificar la cuenta de ${p.nombreCompleto}? Sus avisos activos pasan a ser públicos.`)) return;
    this.run(this.panel.verifyAdvertiser(p.idTrabajador));
  }

  protected observe(p: VerificationProcedure): void {
    const reason = prompt('Motivo de la observación (lo verá el anunciante):');
    if (!reason?.trim()) return;
    this.run(this.panel.observeAdvertiser(p.idTrabajador, reason.trim()));
  }

  protected done(message: string): void {
    this.message.set(message);
    this.error.set('');
    this.load();
    this.changed.emit(message);
  }

  protected scrollToDocuments(event: Event): void {
    event.preventDefault();
    document.getElementById('documentos-cuenta')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  private run(request: ReturnType<PanelService['verifyAdvertiser']>): void {
    this.busy.set(true);
    this.message.set('');
    this.error.set('');
    request.subscribe({
      next: (m) => {
        this.busy.set(false);
        this.done(m);
      },
      error: (e: Error) => {
        this.busy.set(false);
        this.error.set(e.message);
        this.load();
      },
    });
  }

  private load(): void {
    this.panel.verificationProcedure(this.advertiserId()).subscribe({
      next: (p) => {
        if (!p) {
          this.error.set('No se encontró el procedimiento de verificación.');
          return;
        }
        this.procedure.set({
          ...p,
          pasos: p.pasos ?? [],
          faltantes: p.faltantes ?? [],
          documentosCuenta: p.documentosCuenta ?? [],
          eventos: p.eventos ?? [],
        });
      },
      error: (e: Error) => this.error.set(e.message),
    });
  }
}
