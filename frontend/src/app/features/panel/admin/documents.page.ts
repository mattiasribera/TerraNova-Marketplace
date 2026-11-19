import { Component, inject, signal } from '@angular/core';
import { PropertyDocument } from '../../../core/panel.models';
import { PanelService } from '../../../core/panel.service';
import { DocumentReviewList } from './document-review-list';

@Component({
  selector: 'app-admin-documents-page',
  imports: [DocumentReviewList],
  template: `
    <h1>Documentos por revisar</h1>
    <p class="muted">Compará el folio real con la dirección y el titular del aviso. Al aprobar un folio real, la propiedad
      muestra "Papeles verificados". Rechazá con un motivo claro: lo verá el anunciante.</p>
    @if (message()) { <p class="info" role="status">{{ message() }}</p> }
    @if (loaded()) {
      <app-document-review-list
        [documents]="documents()"
        emptyText="No hay documentos pendientes."
        (changed)="done($event)"
        (failed)="message.set($event)" />
    } @else {
      <p class="muted">Cargando...</p>
    }
  `,
})
export class AdminDocumentsPage {
  private readonly panel = inject(PanelService);
  protected readonly documents = signal<PropertyDocument[]>([]);
  protected readonly loaded = signal(false);
  protected readonly message = signal('');

  constructor() {
    this.load();
  }

  protected done(message: string): void {
    this.message.set(message);
    this.load();
  }

  private load(): void {
    this.panel.pendingDocuments().subscribe({
      next: (list) => {
        this.documents.set(list ?? []);
        this.loaded.set(true);
      },
      error: (e: Error) => {
        this.message.set(e.message);
        this.loaded.set(true);
      },
    });
  }
}
