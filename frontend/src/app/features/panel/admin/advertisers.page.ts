import { DatePipe } from '@angular/common';
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminAdvertiser, advertiserStatus, AdvertiserStatus, planName } from '../../../core/panel.models';
import { PanelService } from '../../../core/panel.service';

const STATUSES: AdvertiserStatus[] = ['Pendiente', 'Verificado', 'Suspendido'];

@Component({
  selector: 'app-admin-advertisers-page',
  imports: [DatePipe, FormsModule, RouterLink],
  template: `
    <h1>Anunciantes</h1>
    <form class="filters" (ngSubmit)="load()">
      <input name="buscar" type="search" [(ngModel)]="search" placeholder="Nombre, CI, NIT, email o teléfono" aria-label="Buscar" />
      <select name="estado" [(ngModel)]="status" (ngModelChange)="load()" aria-label="Estado">
        <option value="">Todos</option>
        @for (s of statuses; track s) { <option [value]="s">{{ s }}</option> }
      </select>
      <button class="btn small" type="submit">Buscar</button>
    </form>
    @if (message()) { <p class="error" role="alert">{{ message() }}</p> }

    <div class="table-wrap">
      <table>
        <thead>
          <tr><th>Anunciante</th><th>CI / NIT</th><th>Plan</th><th>Propiedades activas</th><th>Documentos pendientes</th><th>Estado</th></tr>
        </thead>
        <tbody>
          @for (a of advertisers(); track a.idTrabajador) {
            <tr>
              <td>
                <a [routerLink]="['/panel/admin/anunciantes', a.idTrabajador]">{{ a.nombreCompleto }}</a><br />
                <small class="muted">{{ a.email }} · {{ a.telefono }}</small><br />
                <small class="muted">Desde {{ a.fechaRegistro | date: 'dd/MM/yyyy' }}</small>
              </td>
              <td>CI {{ a.ci }}<br /><small class="muted">NIT {{ a.nit || '-' }}</small></td>
              <td>{{ plan(a) }}
                @if (a.planVence) { <br /><small class="muted">vence {{ a.planVence | date: 'dd/MM/yy' }}</small> }
              </td>
              <td>{{ a.propiedadesActivas }}</td>
              <td>
                @if (a.documentosPendientes) { <span class="tag warn">{{ a.documentosPendientes }}</span> } @else { 0 }
              </td>
              <td><span class="tag" [class.ok]="state(a) === 'Verificado'" [class.warn]="state(a) === 'Pendiente'" [class.bad]="state(a) === 'Suspendido'">{{ state(a) }}</span></td>
            </tr>
          } @empty {
            <tr><td colspan="6" class="muted">{{ loading() ? 'Cargando...' : 'No hay anunciantes con ese filtro.' }}</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: `
    table { min-width: 720px; }
    .filters { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 180px) auto; gap: 8px; margin-bottom: 12px; }
    @media (max-width: 560px) { .filters { grid-template-columns: minmax(0, 1fr) auto; } .filters input { grid-column: 1 / -1; } }
  `,
})
export class AdminAdvertisersPage implements OnInit {
  /** Optional "?estado=" query param (bound with withComponentInputBinding), used by the summary links. */
  readonly estado = input<string>();

  private readonly panel = inject(PanelService);
  protected readonly statuses = STATUSES;
  protected search = '';
  protected status: AdvertiserStatus | '' = '';
  protected readonly advertisers = signal<AdminAdvertiser[]>([]);
  protected readonly loading = signal(true);
  protected readonly message = signal('');
  protected readonly state = advertiserStatus;
  protected readonly plan = (a: AdminAdvertiser) => planName(a.plan);

  ngOnInit(): void {
    const initial = this.estado();
    if (initial && (STATUSES as string[]).includes(initial)) this.status = initial as AdvertiserStatus;
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.message.set('');
    this.panel.adminAdvertisers(this.search.trim(), this.status).subscribe({
      next: (list) => {
        this.advertisers.set(list ?? []);
        this.loading.set(false);
      },
      error: (e: Error) => {
        this.message.set(e.message);
        this.loading.set(false);
      },
    });
  }
}
