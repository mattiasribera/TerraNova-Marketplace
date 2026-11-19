import { DatePipe } from '@angular/common';
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  ACCOUNT_DOCUMENT_TYPES,
  AccountDocumentType,
  ChecklistItem,
  DOCUMENT_TYPE_LABELS,
  MyVerification,
  PropertyDocument,
  VerificationStep,
} from '../../core/panel.models';
import { PanelService } from '../../core/panel.service';
import { DocumentViewer } from '../../shared/document-viewer';

const MAX_BYTES = 8 * 1024 * 1024;
const ACCEPTED = ['image/jpeg', 'image/png', 'image/webp'];

const STATUS_LABELS: Record<VerificationStep['estado'], string> = {
  Pendiente: 'Pendiente',
  Cumplido: 'Cumplido',
  Observado: 'Observado',
  NoAplica: 'No aplica',
};

/** "Tu verificación": the advertiser's own verification steps and CI photo uploads. */
@Component({
  selector: 'app-my-verification',
  imports: [DatePipe, RouterLink, DocumentViewer],
  template: `
    <section class="box">
      <h2>Tu verificación</h2>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      @if (message()) { <p class="info" role="status">{{ message() }}</p> }

      @if (data(); as v) {
        <ol class="steps">
          @for (s of v.pasos; track s.codigo; let i = $index) {
            <li class="step">
              <span class="num" [class.done]="s.estado === 'Cumplido'" aria-hidden="true">{{ i + 1 }}</span>
              <div class="body">
                <div class="row">
                  <strong>{{ s.titulo }}</strong>
                  <span class="tag" [class.ok]="s.estado === 'Cumplido'" [class.bad]="s.estado === 'Observado'"
                    [class.warn]="s.estado === 'Pendiente'" [class.off]="s.estado === 'NoAplica'">{{ statusLabel(s) }}</span>
                </div>
                @switch (s.codigo) {
                  @case ('IDENTIDAD') {
                    <small class="muted">Subí abajo las fotos del anverso y el reverso de tu CI.</small>
                  }
                  @case ('CONTACTO') {
                    <small class="muted">Te vamos a llamar al {{ phone() }}.</small>
                  }
                  @case ('NIT') {
                    <small class="muted">{{ s.estado === 'NoAplica' ? 'No aplica' : 'Revisamos tu NIT en el padrón del SIN.' }}</small>
                  }
                  @case ('TITULARIDAD') {
                    <small class="muted">Subí el folio real de una de tus propiedades. <a routerLink="/panel/propiedades">Ir a mis propiedades</a></small>
                  }
                  @default {
                    <small class="muted">{{ s.descripcion }}</small>
                  }
                }
                @if (s.estado === 'Observado' && s.nota) { <p class="note">{{ s.nota }}</p> }
              </div>
            </li>
          }
        </ol>

        <h3>Fotos de tu CI</h3>
        <p class="muted small">Las fotos de tu CI son privadas: solo las ve el equipo de TerraNova, siempre con marca de agua.</p>
        <div class="uploads">
          @for (t of types; track t) {
            <label class="btn outline small pick" [class.disabled]="uploading() !== null || approved(t)">
              {{ uploading() === t ? 'Subiendo...' : (current(t) ? 'Reemplazar ' : 'Subir ') + labels[t] }}
              <input type="file" accept="image/jpeg,image/png,image/webp" (change)="upload(t, $event)"
                [disabled]="uploading() !== null || approved(t)" hidden />
            </label>
          }
        </div>
        <small class="muted">JPG, PNG o WEBP de hasta 8 MB. Subir una nueva foto reemplaza la anterior si todavía no fue aprobada.</small>

        <ul class="list">
          @for (d of v.documentosCuenta; track d.id) {
            <li>
              <div class="info-col">
                <strong>{{ labels[d.tipo] ?? d.tipo }}</strong>
                <small class="muted">{{ d.nombreOriginal }} · subido el {{ d.fechaSubida | date: 'dd/MM/yyyy' }}</small>
                <span>
                  <span class="tag" [class.ok]="d.estado === 'Aprobado'" [class.warn]="d.estado === 'Pendiente'" [class.bad]="d.estado === 'Rechazado'">
                    {{ d.estado === 'Pendiente' ? 'En revisión' : d.estado }}
                  </span>
                </span>
                @if (d.estado === 'Rechazado' && d.observacion) { <small class="error">Motivo: {{ d.observacion }}</small> }
              </div>
              <div class="row-actions">
                <button type="button" class="btn outline small" (click)="viewing.set(d)">Ver</button>
                @if (d.estado !== 'Aprobado') {
                  <button type="button" class="btn outline small" (click)="remove(d)">Eliminar</button>
                }
              </div>
            </li>
          } @empty {
            <li class="muted">Todavía no subiste las fotos de tu CI.</li>
          }
        </ul>

        @if (checks().length) {
          <details>
            <summary>Qué revisamos en tu CI</summary>
            <ul class="checks">
              @for (c of checks(); track c.codigo) { <li>{{ c.texto }}</li> }
            </ul>
          </details>
        }
      } @else if (!error()) {
        <p class="muted">Cargando...</p>
      }
    </section>

    @if (viewing(); as d) {
      <app-document-viewer [document]="d" (closed)="viewing.set(null)" />
    }
  `,
  styles: `
    .box { margin-top: 20px; }
    h3 { margin: 8px 0 0; font-size: 16px; }
    .small { font-size: 13px; margin: 0; }
    .steps { list-style: none; margin: 0; padding: 0; display: grid; gap: 8px; }
    .step { display: flex; gap: 10px; padding: 10px; border: 1px solid var(--border); border-radius: 10px; }
    .num {
      flex: none; display: grid; place-items: center; width: 26px; height: 26px; border-radius: 50%;
      background: var(--border); font-weight: 700; font-size: 13px;
    }
    .num.done { background: var(--brand); color: #fff; }
    .body { display: grid; gap: 4px; min-width: 0; flex: 1; }
    .body small { overflow-wrap: anywhere; }
    .row { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; }
    .note { margin: 0; padding: 6px 10px; border-radius: 8px; background: #fde7e5; color: #8c1d16; font-size: 14px; overflow-wrap: anywhere; }
    .uploads { display: flex; flex-wrap: wrap; gap: 8px; }
    .pick { cursor: pointer; }
    .pick.disabled { opacity: 0.55; cursor: not-allowed; }
    .list { list-style: none; margin: 0; padding: 0; display: grid; gap: 8px; }
    .list li { display: flex; flex-wrap: wrap; justify-content: space-between; gap: 8px; padding: 10px; border: 1px solid var(--border); border-radius: 10px; }
    .list li.muted { border-style: dashed; }
    .info-col { display: grid; gap: 2px; min-width: 0; }
    .info-col small { overflow-wrap: anywhere; }
    .row-actions { display: flex; gap: 6px; align-items: flex-start; }
    .checks { margin: 6px 0 0; padding-left: 20px; font-size: 14px; }
    summary { cursor: pointer; color: var(--brand); }
  `,
})
export class MyVerificationPanel implements OnInit {
  /** Registered phone, shown in the CONTACTO step. */
  readonly phone = input('');

  private readonly panel = inject(PanelService);
  protected readonly labels: Partial<Record<string, string>> = DOCUMENT_TYPE_LABELS;
  protected readonly types = ACCOUNT_DOCUMENT_TYPES;
  protected readonly data = signal<MyVerification | null>(null);
  protected readonly checks = signal<ChecklistItem[]>([]);
  protected readonly viewing = signal<PropertyDocument | null>(null);
  protected readonly uploading = signal<AccountDocumentType | null>(null);
  protected readonly message = signal('');
  protected readonly error = signal('');

  ngOnInit(): void {
    this.load();
    // Optional: what the team reviews. Failing to load it is not an error for the advertiser.
    this.panel.documentChecklist().subscribe({
      next: (c) => {
        const seen = new Set<string>();
        const items = [...(c.CiAnverso ?? []), ...(c.CiReverso ?? [])].filter((i) => !seen.has(i.texto) && !!seen.add(i.texto));
        this.checks.set(items);
      },
      error: () => this.checks.set([]),
    });
  }

  protected statusLabel(s: VerificationStep): string {
    return STATUS_LABELS[s.estado] ?? s.estado;
  }

  /** Latest account document of a type (the API replaces non-approved ones). */
  protected current(type: AccountDocumentType): PropertyDocument | undefined {
    return this.data()?.documentosCuenta.find((d) => d.tipo === type);
  }

  protected approved(type: AccountDocumentType): boolean {
    return this.current(type)?.estado === 'Aprobado';
  }

  protected upload(type: AccountDocumentType, event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;
    this.message.set('');
    if (!ACCEPTED.includes(file.type)) {
      this.error.set('Elegí una imagen JPG, PNG o WEBP.');
      return;
    }
    if (file.size > MAX_BYTES) {
      this.error.set('La foto no puede pesar más de 8 MB.');
      return;
    }
    this.uploading.set(type);
    this.error.set('');
    this.panel.uploadAccountDocument(type, file).subscribe({
      next: () => {
        this.uploading.set(null);
        this.message.set(`${this.labels[type]} subido. El equipo de TerraNova lo va a revisar.`);
        this.load();
      },
      error: (e: Error) => {
        this.uploading.set(null);
        this.error.set(e.message);
      },
    });
  }

  protected remove(d: PropertyDocument): void {
    if (!confirm(`¿Eliminar "${d.nombreOriginal}"?`)) return;
    this.error.set('');
    this.panel.deleteDocument(d.id).subscribe({
      next: (m) => {
        this.message.set(m);
        this.load();
      },
      error: (e: Error) => this.error.set(e.message),
    });
  }

  private load(): void {
    this.panel.myVerification().subscribe({
      next: (v) => {
        if (!v) {
          this.error.set('No se pudo cargar tu verificación.');
          return;
        }
        this.data.set({ ...v, pasos: v.pasos ?? [], documentosCuenta: v.documentosCuenta ?? [] });
      },
      error: (e: Error) => this.error.set(e.message),
    });
  }
}
