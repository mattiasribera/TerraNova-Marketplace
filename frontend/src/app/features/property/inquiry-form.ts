import { Component, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MarketplaceService } from '../../core/marketplace.service';
import { NewInquiry } from '../../core/models';

/** Contact / visit request form. The API validates everything again (never trust the browser). */
@Component({
  selector: 'app-inquiry-form',
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <form class="box" [formGroup]="form" (ngSubmit)="submit()">
      <h2>Contactar al anunciante</h2>

      <div class="tabs" role="radiogroup" aria-label="Tipo de consulta">
        <label><input type="radio" formControlName="tipo" value="Contacto" /> Hacer una consulta</label>
        <label><input type="radio" formControlName="tipo" value="Visita" /> Pedir una visita</label>
      </div>

      <label>Nombre completo
        <input formControlName="nombre" autocomplete="name" />
      </label>
      <label>Teléfono / WhatsApp
        <input formControlName="telefono" type="tel" autocomplete="tel" placeholder="70000000" />
      </label>
      <label>Email (opcional)
        <input formControlName="email" type="email" autocomplete="email" />
      </label>
      @if (form.controls.tipo.value === 'Visita') {
        <label>Fecha y hora preferida
          <input formControlName="fechaPreferida" type="datetime-local" [min]="minDate" />
        </label>
      }
      <label>Mensaje
        <textarea formControlName="mensaje" rows="3" placeholder="Hola, me interesa esta propiedad..."></textarea>
      </label>
      <label class="check">
        <input type="checkbox" formControlName="aceptaPrivacidad" />
        <span>Acepto la <a routerLink="/legal/privacidad" target="_blank">política de privacidad</a> y que mis datos se compartan solo con este anunciante.</span>
      </label>

      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      @if (success()) { <p class="ok" role="status">{{ success() }}</p> }

      <button type="submit" class="btn" [disabled]="sending()">{{ sending() ? 'Enviando...' : 'Enviar' }}</button>
    </form>
  `,
  styles: `
    .box { display: grid; gap: 12px; padding: 20px; background: var(--surface); border: 1px solid var(--border); border-radius: 12px; }
    h2 { margin: 0; font-size: 18px; }
    label { display: grid; gap: 4px; font-size: 14px; }
    .tabs { display: flex; flex-wrap: wrap; gap: 12px; }
    .tabs label, .check { display: flex; gap: 8px; align-items: flex-start; }
    .error { color: #b3261e; margin: 0; }
    .ok { color: var(--brand); margin: 0; font-weight: 600; }
  `,
})
export class InquiryForm {
  readonly propertyId = input.required<number>();

  private readonly market = inject(MarketplaceService);
  protected readonly minDate = new Date(Date.now() - new Date().getTimezoneOffset() * 60000).toISOString().slice(0, 16);
  protected readonly sending = signal(false);
  protected readonly error = signal('');
  protected readonly success = signal('');

  protected readonly form = inject(FormBuilder).nonNullable.group({
    tipo: 'Contacto' as 'Contacto' | 'Visita',
    nombre: ['', [Validators.required, Validators.minLength(2)]],
    telefono: ['', [Validators.required, Validators.pattern(/^\+?[0-9 ]{7,20}$/)]],
    email: ['', Validators.email],
    fechaPreferida: '',
    mensaje: '',
    aceptaPrivacidad: [false, Validators.requiredTrue],
  });

  protected submit(): void {
    this.error.set('');
    this.success.set('');
    const v = this.form.getRawValue();

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set(
        !v.aceptaPrivacidad
          ? 'Tenés que aceptar la política de privacidad.'
          : 'Revisá el nombre y el teléfono (solo números, mínimo 7).',
      );
      return;
    }
    if (v.tipo === 'Visita' && !v.fechaPreferida) {
      this.error.set('Elegí la fecha y hora para la visita.');
      return;
    }

    const inquiry: NewInquiry = {
      idPropiedad: this.propertyId(),
      tipo: v.tipo,
      nombre: v.nombre,
      telefono: v.telefono,
      email: v.email || undefined,
      mensaje: v.mensaje || undefined,
      fechaPreferida: v.tipo === 'Visita' ? v.fechaPreferida : undefined,
      aceptaPrivacidad: v.aceptaPrivacidad,
    };

    this.sending.set(true);
    this.market.sendInquiry(inquiry).subscribe({
      next: (message) => {
        this.success.set(message);
        this.form.reset();
        this.sending.set(false);
      },
      error: (e: Error) => {
        this.error.set(e.message);
        this.sending.set(false);
      },
    });
  }
}
