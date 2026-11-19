import { DatePipe } from '@angular/common';
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DOCUMENT_TYPE_LABELS, PROPERTY_DOCUMENT_TYPES, PropertyDocument, PropertyDocumentType } from '../../core/panel.models';
import { PanelService } from '../../core/panel.service';
import { DocumentViewer } from '../../shared/document-viewer';

const MAX_BYTES = 8 * 1024 * 1024;
const MAX_DOCUMENTS = 10;
const ACCEPTED = ['image/jpeg', 'image/png', 'image/webp'];

/** "Documentos de la propiedad": private papers of one listing, uploaded by its advertiser. */
@Component({
  selector: 'app-listing-documents',
  imports: [DatePipe, FormsModule, DocumentViewer],
  template: `
    <section class="box docs">
      <h2>Documentos de la propiedad</h2>
      <p class="muted">Son privados: solo vos y el equipo de TerraNova los ven, y siempre se muestran con marca de agua.</p>

      <div class="upload">
        <label>Tipo de documento
          <select name="docType" [(ngModel)]="type">
            @for (t of types; track t) { <option [value]="t">{{ labels[t] }}</option> }
          </select>
        </label>
        <label class="btn outline small pick" [class.disabled]="uploading() || full()">
          {{ uploading() ? 'Subiendo...' : 'Subí una foto o escaneo' }}
          <input type="file" accept="image/jpeg,image/png,image/webp" (change)="upload($event)" [disabled]="uploading() || full()" hidden />
        </label>
      </div>
      <small class="muted">JPG, PNG o WEBP de hasta 8 MB. Máximo {{ maxDocuments }} documentos por propiedad.</small>

      @if (message()) { <p class="info" role="status">{{ message() }}</p> }
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }

      <ul class="list">
        @for (d of documents(); track d.id) {
          <li>
            <div class="info-col">
              <strong>{{ labels[d.tipo] ?? d.tipo }}</strong>
              <small class="muted">{{ d.nombreOriginal }} · subido el {{ d.fechaSubida | date: 'dd/MM/yyyy' }}</small>
              <span>
                <span class="tag" [class.ok]="d.estado === 'Aprobado'" [class.warn]="d.estado === 'Pendiente'" [class.bad]="d.estado === 'Rechazado'">
                  {{ statusLabel(d) }}
                </span>
              </span>
              @if (d.estado === 'Rechazado' && d.observacion) {
                <small class="error">Motivo: {{ d.observacion }}</small>
              }
            </div>
            <div class="row-actions">
              <button type="button" class="btn outline small" (click)="viewing.set(d)">Ver</button>
              @if (d.estado !== 'Aprobado') {
                <button type="button" class="btn outline small" (click)="remove(d)">Eliminar</button>
              }
            </div>
          </li>
        } @empty {
          <li class="muted">Todavía no subiste documentos de esta propiedad.</li>
        }
      </ul>
    </section>

    @if (viewing(); as d) {
      <app-document-viewer [document]="d" (closed)="viewing.set(null)" />
    }
  `,
  styles: `
    .docs { margin-top: 20px; }
    .upload { display: grid; grid-template-columns: minmax(0, 1fr) auto; gap: 12px; align-items: end; }
    .pick { cursor: pointer; }
    .pick.disabled { opacity: 0.55; cursor: not-allowed; }
    .list { list-style: none; margin: 0; padding: 0; display: grid; gap: 8px; }
    .list li { display: flex; flex-wrap: wrap; justify-content: space-between; gap: 8px; padding: 10px; border: 1px solid var(--border); border-radius: 10px; }
    .list li.muted { border-style: dashed; }
    .info-col { display: grid; gap: 2px; min-width: 0; }
    .info-col small { overflow-wrap: anywhere; }
    .row-actions { display: flex; gap: 6px; align-items: flex-start; }
    @media (max-width: 560px) { .upload { grid-template-columns: minmax(0, 1fr); } }
  `,
})
export class ListingDocuments implements OnInit {
  readonly propertyId = input.required<number>();

  private readonly panel = inject(PanelService);
  protected readonly labels: Partial<Record<string, string>> = DOCUMENT_TYPE_LABELS;
  protected readonly types = PROPERTY_DOCUMENT_TYPES;
  protected readonly maxDocuments = MAX_DOCUMENTS;
  protected type: PropertyDocumentType = 'FolioReal';
  protected readonly documents = signal<PropertyDocument[]>([]);
  protected readonly viewing = signal<PropertyDocument | null>(null);
  protected readonly uploading = signal(false);
  protected readonly message = signal('');
  protected readonly error = signal('');

  ngOnInit(): void {
    this.load();
  }

  protected full(): boolean {
    return this.documents().length >= MAX_DOCUMENTS;
  }

  protected statusLabel(d: PropertyDocument): string {
    return d.estado === 'Pendiente' ? 'En revisión' : d.estado;
  }

  protected upload(event: Event): void {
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
      this.error.set('El documento no puede pesar más de 8 MB.');
      return;
    }
    this.uploading.set(true);
    this.error.set('');
    this.panel.uploadDocument(this.propertyId(), this.type, file).subscribe({
      next: () => {
        this.uploading.set(false);
        this.message.set('Documento subido. Un administrador lo va a revisar.');
        this.load();
      },
      error: (e: Error) => {
        this.uploading.set(false);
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
    this.panel.propertyDocuments(this.propertyId()).subscribe({
      next: (list) => this.documents.set(list ?? []),
      error: (e: Error) => this.error.set(e.message),
    });
  }
}
