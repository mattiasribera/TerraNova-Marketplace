import { DatePipe } from '@angular/common';
import { Component, inject, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DOCUMENT_TYPE_LABELS, PropertyDocument } from '../../../core/panel.models';
import { PanelService } from '../../../core/panel.service';
import { DocumentViewer } from '../../../shared/document-viewer';

/** Table of documents with the admin review actions (Ver / Aprobar / Rechazar). */
@Component({
  selector: 'app-document-review-list',
  imports: [DatePipe, RouterLink, DocumentViewer],
  template: `
    <div class="table-wrap">
      <table>
        <thead>
          <tr>
            <th>Documento</th>
            <th>Propiedad</th>
            @if (showAdvertiser()) { <th>Anunciante</th> }
            <th>Subido</th>
            <th>Estado</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          @for (d of documents(); track d.id) {
            <tr>
              <td>{{ labels[d.tipo] ?? d.tipo }}<br /><small class="muted name">{{ d.nombreOriginal }} · {{ size(d) }}</small></td>
              <td><a [routerLink]="['/propiedad', d.idPropiedad]" target="_blank">{{ d.tituloPropiedad }}</a></td>
              @if (showAdvertiser()) {
                <td><a [routerLink]="['/panel/admin/anunciantes', d.idTrabajador]">{{ d.anunciante }}</a></td>
              }
              <td>{{ d.fechaSubida | date: 'dd/MM/yy HH:mm' }}</td>
              <td>
                <span class="tag" [class.ok]="d.estado === 'Aprobado'" [class.warn]="d.estado === 'Pendiente'" [class.bad]="d.estado === 'Rechazado'">{{ d.estado }}</span>
                @if (d.observacion) { <br /><small class="muted">{{ d.observacion }}</small> }
              </td>
              <td>
                <div class="actions">
                  <button type="button" class="btn outline small" (click)="viewing.set(d)">Ver</button>
                  @if (d.estado !== 'Aprobado') {
                    <button type="button" class="btn small" (click)="approve(d)">Aprobar</button>
                  }
                  @if (d.estado !== 'Rechazado') {
                    <button type="button" class="btn outline small" (click)="reject(d)">Rechazar</button>
                  }
                </div>
              </td>
            </tr>
          } @empty {
            <tr><td [attr.colspan]="showAdvertiser() ? 6 : 5" class="muted">{{ emptyText() }}</td></tr>
          }
        </tbody>
      </table>
    </div>

    @if (viewing(); as d) {
      <app-document-viewer [document]="d" (closed)="viewing.set(null)" />
    }
  `,
  styles: `
    table { min-width: 680px; }
    .actions { display: flex; gap: 6px; flex-wrap: wrap; }
    .name { overflow-wrap: anywhere; }
  `,
})
export class DocumentReviewList {
  readonly documents = input.required<PropertyDocument[]>();
  readonly showAdvertiser = input(true);
  readonly emptyText = input('No hay documentos.');
  /** Emits the API message after an approval or rejection, so the parent reloads. */
  readonly changed = output<string>();
  readonly failed = output<string>();

  private readonly panel = inject(PanelService);
  protected readonly labels: Partial<Record<string, string>> = DOCUMENT_TYPE_LABELS;
  protected readonly viewing = signal<PropertyDocument | null>(null);

  protected size(d: PropertyDocument): string {
    return d.tamanoBytes >= 1024 * 1024
      ? `${(d.tamanoBytes / (1024 * 1024)).toFixed(1)} MB`
      : `${Math.max(1, Math.round(d.tamanoBytes / 1024))} KB`;
  }

  protected approve(d: PropertyDocument): void {
    if (!confirm(`¿Aprobar "${this.labels[d.tipo] ?? d.tipo}" de ${d.tituloPropiedad}?`)) return;
    this.panel.approveDocument(d.id).subscribe({
      next: (m) => this.changed.emit(m),
      error: (e: Error) => this.failed.emit(e.message),
    });
  }

  protected reject(d: PropertyDocument): void {
    const reason = prompt('Motivo del rechazo (lo verá el anunciante):');
    if (!reason?.trim()) return;
    this.panel.rejectDocument(d.id, reason.trim()).subscribe({
      next: (m) => this.changed.emit(m),
      error: (e: Error) => this.failed.emit(e.message),
    });
  }
}
