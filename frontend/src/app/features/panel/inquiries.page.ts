import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Inquiry } from '../../core/panel.models';
import { PanelService } from '../../core/panel.service';

@Component({
  selector: 'app-inquiries-page',
  imports: [DatePipe, FormsModule, RouterLink],
  template: `
    <div class="head">
      <h1>Consultas</h1>
      <select [(ngModel)]="status" (ngModelChange)="load()" aria-label="Filtrar por estado">
        <option value="">Todas</option>
        <option>Nueva</option><option>Atendida</option><option>Descartada</option>
      </select>
    </div>
    @if (message()) { <p class="info" role="status">{{ message() }}</p> }
    @for (c of inquiries(); track c.id) {
      <article class="box item" [class.new]="c.estado === 'Nueva'">
        <div class="top">
          <strong>{{ c.tipo === 'Visita' ? 'Pedido de visita' : 'Consulta' }} · <a [routerLink]="['/propiedad', c.idPropiedad]">{{ c.tituloPropiedad }}</a></strong>
          <span class="muted">{{ c.fechaCreacion | date: 'dd/MM/yyyy HH:mm' }}</span>
        </div>
        <p>{{ c.nombre }} · <a [href]="'tel:' + c.telefono">{{ c.telefono }}</a>
          · <a [href]="whatsapp(c)" target="_blank" rel="noopener">WhatsApp</a>
          @if (c.email) { · <a [href]="'mailto:' + c.email">{{ c.email }}</a> }
        </p>
        @if (c.fechaPreferida) { <p><strong>Fecha preferida:</strong> {{ c.fechaPreferida | date: 'EEEE dd/MM HH:mm' }}</p> }
        @if (c.mensaje) { <p class="msg">"{{ c.mensaje }}"</p> }
        <div class="actions">
          <span class="tag">{{ c.estado }}</span>
          @if (c.estado !== 'Atendida') { <button class="btn small" (click)="setStatus(c, 'Atendida')">Marcar atendida</button> }
          @if (c.estado === 'Nueva') { <button class="btn outline small" (click)="setStatus(c, 'Descartada')">Descartar</button> }
        </div>
      </article>
    } @empty {
      <p class="muted">No hay consultas{{ status ? ' en estado ' + status : '' }}.</p>
    }
  `,
  styles: `
    .head { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 12px; }
    .head select { max-width: 180px; }
    .item { margin-bottom: 10px; gap: 6px; }
    .item.new { border-left: 4px solid var(--brand); }
    .item p { margin: 0; }
    .top { display: flex; justify-content: space-between; flex-wrap: wrap; gap: 8px; }
    .msg { font-style: italic; color: var(--muted); }
    .actions { display: flex; gap: 8px; align-items: center; flex-wrap: wrap; }
    .tag { font-size: 12px; padding: 2px 8px; border-radius: 999px; background: var(--brand-soft); color: var(--brand); }
  `,
})
export class InquiriesPage {
  private readonly panel = inject(PanelService);
  protected status = 'Nueva';
  protected readonly inquiries = signal<Inquiry[]>([]);
  protected readonly message = signal('');

  constructor() {
    this.load();
  }

  protected load(): void {
    this.panel.inquiries(this.status || undefined).subscribe({
      next: (list) => this.inquiries.set(list),
      error: (e: Error) => this.message.set(e.message),
    });
  }

  protected setStatus(inquiry: Inquiry, status: string): void {
    this.panel.setInquiryStatus(inquiry.id, status).subscribe({
      next: () => this.load(),
      error: (e: Error) => this.message.set(e.message),
    });
  }

  protected whatsapp(c: Inquiry): string {
    const phone = c.telefono.replace(/\D/g, '');
    const full = phone.length === 8 ? `591${phone}` : phone;
    return `https://wa.me/${full}?text=${encodeURIComponent(`Hola ${c.nombre}, te escribo por tu consulta sobre "${c.tituloPropiedad}".`)}`;
  }
}
