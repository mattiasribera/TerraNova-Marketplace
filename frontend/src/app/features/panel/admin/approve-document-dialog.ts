import { Component, computed, DestroyRef, inject, input, OnInit, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ChecklistItem, DOCUMENT_TYPE_LABELS, PropertyDocument } from '../../../core/panel.models';
import { PanelService } from '../../../core/panel.service';
import { DocumentViewer } from '../../../shared/document-viewer';

/**
 * Approval of one document: the reviewer must confirm every checklist item of
 * its type before "Aprobar" is enabled. Sends the confirmed item codes.
 */
@Component({
  selector: 'app-approve-document-dialog',
  imports: [DocumentViewer],
  host: { '(document:keydown.escape)': 'onEscape()' },
  template: `
    <div class="backdrop" (click)="close()"></div>
    <div class="dialog" role="dialog" aria-modal="true" aria-labelledby="approve-title">
      <header>
        <div class="title">
          <strong id="approve-title">Aprobar {{ label() }}</strong>
          <small class="muted">{{ document().tituloPropiedad }} · {{ document().anunciante }}</small>
        </div>
        <button type="button" class="btn outline small" (click)="viewing.set(true)">Ver documento</button>
      </header>

      @if (loading()) {
        <p class="muted">Cargando lista de control...</p>
      } @else if (items().length) {
        <p class="muted small">Confirmá cada punto después de revisar el documento:</p>
        <ul class="checks">
          @for (item of items(); track item.codigo) {
            <li>
              <label>
                <input type="checkbox" [checked]="checked().has(item.codigo)" (change)="toggle(item.codigo)" />
                <span>{{ item.texto }}</span>
              </label>
            </li>
          }
        </ul>
      } @else if (!error()) {
        <p class="muted">Este tipo de documento no tiene lista de control.</p>
      }

      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }

      <footer>
        <button type="button" class="btn outline small" (click)="close()">Cancelar</button>
        <button type="button" class="btn small" [disabled]="!canApprove()" (click)="approve()">
          {{ sending() ? 'Aprobando...' : 'Aprobar' }}
        </button>
      </footer>
    </div>

    @if (viewing()) {
      <app-document-viewer [document]="document()" (closed)="viewing.set(false)" />
    }
  `,
  styles: `
    :host { position: fixed; inset: 0; z-index: 900; display: grid; place-items: center; padding: 16px; }
    .backdrop { position: absolute; inset: 0; background: rgb(0 0 0 / 0.5); }
    .dialog {
      position: relative; display: grid; gap: 12px; width: min(520px, 100%);
      max-height: calc(100vh - 32px); overflow-y: auto; padding: 16px;
      background: var(--surface); border-radius: 12px;
    }
    header { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: flex-start; gap: 8px; }
    .title { display: grid; min-width: 0; }
    .title small { overflow-wrap: anywhere; }
    .small { font-size: 13px; margin: 0; }
    .checks { list-style: none; margin: 0; padding: 0; display: grid; gap: 8px; }
    .checks label { display: flex; gap: 10px; align-items: flex-start; cursor: pointer; overflow-wrap: anywhere; }
    .checks input { width: auto; margin-top: 3px; flex: none; }
    footer { display: flex; justify-content: flex-end; gap: 8px; flex-wrap: wrap; }
  `,
})
export class ApproveDocumentDialog implements OnInit {
  readonly document = input.required<PropertyDocument>();
  /** Emits the API message after a successful approval. */
  readonly approved = output<string>();
  readonly closed = output<void>();

  private readonly panel = inject(PanelService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly items = signal<ChecklistItem[]>([]);
  protected readonly checked = signal<ReadonlySet<string>>(new Set());
  protected readonly loading = signal(true);
  protected readonly sending = signal(false);
  protected readonly viewing = signal(false);
  protected readonly error = signal('');
  protected readonly canApprove = computed(
    () => !this.loading() && !this.sending() && this.items().every((i) => this.checked().has(i.codigo)),
  );

  protected label(): string {
    return DOCUMENT_TYPE_LABELS[this.document().tipo] ?? this.document().tipo;
  }

  ngOnInit(): void {
    this.panel.documentChecklist().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (checklist) => {
        this.items.set(checklist[this.document().tipo] ?? []);
        this.loading.set(false);
      },
      error: (e: Error) => {
        this.error.set(e.message);
        this.loading.set(false);
      },
    });
  }

  protected toggle(code: string): void {
    const next = new Set(this.checked());
    if (next.has(code)) next.delete(code);
    else next.add(code);
    this.checked.set(next);
  }

  protected approve(): void {
    if (!this.canApprove()) return;
    this.sending.set(true);
    this.error.set('');
    const checks = this.items().map((i) => i.codigo).filter((c) => this.checked().has(c));
    this.panel.approveDocument(this.document().id, checks).subscribe({
      next: (m) => {
        this.sending.set(false);
        this.approved.emit(m);
      },
      error: (e: Error) => {
        this.sending.set(false);
        this.error.set(e.message);
      },
    });
  }

  protected onEscape(): void {
    // The viewer handles its own Escape; only close the dialog when it is not open.
    if (!this.viewing()) this.close();
  }

  protected close(): void {
    this.closed.emit();
  }
}
