import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService, DemoRole } from '../../core/auth.service';
import { environment } from '../../../environments/environment';

/** Only allow internal redirects (avoids open redirects via ?volver=https://...). */
function safeReturnUrl(value: string | null): string {
  return value && value.startsWith('/') && !value.startsWith('//') ? value : '/panel';
}

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="container section narrow">
      <form class="box" [formGroup]="form" (ngSubmit)="submit()">
        <h1>Ingresar</h1>
        <label>Usuario <input formControlName="userName" autocomplete="username" /></label>
        <label>Contraseña
          <span class="pass">
            <input formControlName="password" [type]="showPassword() ? 'text' : 'password'" autocomplete="current-password" />
            <button type="button" class="link" (click)="showPassword.set(!showPassword())">{{ showPassword() ? 'Ocultar' : 'Ver' }}</button>
          </span>
        </label>
        @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
        <button class="btn" type="submit" [disabled]="busy()">{{ busy() ? 'Ingresando...' : 'Ingresar' }}</button>
        <p class="muted">¿Querés publicar? <a routerLink="/registro">Creá tu cuenta</a></p>
      </form>
      @if (demo) {
        <section class="box demo" aria-labelledby="demo-title">
          <h2 id="demo-title">Demo: entrá con un clic</h2>
          <p class="muted">Cuentas de demostración con datos inventados. No hace falta contraseña.</p>
          @for (option of demoOptions; track option.role) {
            <button type="button" class="btn outline demo-option" [disabled]="busy()" (click)="enterDemo(option.role)">
              <strong>{{ option.label }}</strong>
              <span>{{ option.detail }}</span>
            </button>
          }
          <p class="muted">¿Solo querés mirar? <a routerLink="/propiedades">Recorré el catálogo</a> sin cuenta.</p>
        </section>
      }
    </div>
  `,
  styles: `
    .demo { margin-top: 16px; }
    .btn.demo-option { display: grid; gap: 2px; justify-items: start; justify-content: stretch; text-align: left; }
    .btn.demo-option span { font-weight: 400; font-size: 14px; }
  `,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly returnUrl = safeReturnUrl(inject(ActivatedRoute).snapshot.queryParamMap.get('volver'));

  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly showPassword = signal(false);
  protected readonly demo = environment.demo;
  protected readonly demoOptions: { role: DemoRole; label: string; detail: string }[] = [
    { role: 'Anunciante', label: 'Anunciante verificado', detail: 'Sus avisos, consultas recibidas, plan y verificación' },
    { role: 'Agente', label: 'Agente de la inmobiliaria', detail: 'Consultas y gestión interna' },
    { role: 'Admin', label: 'Administrador', detail: 'Verificar anunciantes, revisar documentos y aprobar pagos' },
  ];
  protected readonly form = inject(FormBuilder).nonNullable.group({
    userName: ['', Validators.required],
    password: ['', Validators.required],
  });

  protected submit(): void {
    if (this.form.invalid) {
      this.error.set('Ingresá usuario y contraseña.');
      return;
    }
    const { userName, password } = this.form.getRawValue();
    this.busy.set(true);
    this.error.set('');
    this.follow(this.auth.login(userName, password));
  }

  protected enterDemo(role: DemoRole): void {
    this.busy.set(true);
    this.error.set('');
    this.follow(this.auth.loginDemo(role));
  }

  private follow(signIn: ReturnType<AuthService['login']>): void {
    signIn.subscribe({
      next: () => this.router.navigateByUrl(this.returnUrl),
      error: (e: Error) => {
        this.error.set(e.message);
        this.busy.set(false);
      },
    });
  }
}

@Component({
  selector: 'app-register-page',
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="container section narrow">
      <form class="box" [formGroup]="form" (ngSubmit)="submit()">
        <h1>Crear cuenta de anunciante</h1>
        <p class="muted">Para publicar tus propiedades. Verificamos tus datos antes de que los avisos sean públicos.</p>
        <div class="row">
          <label>Nombre <input formControlName="nombre" autocomplete="given-name" /></label>
          <label>Apellido <input formControlName="apellido" autocomplete="family-name" /></label>
        </div>
        <div class="row">
          <label>CI <input formControlName="ci" placeholder="1234567" /></label>
          <label>NIT (opcional) <input formControlName="nit" inputmode="numeric" /></label>
        </div>
        <div class="row">
          <label>Teléfono / WhatsApp <input formControlName="telefono" type="tel" autocomplete="tel" /></label>
          <label>Email <input formControlName="email" type="email" autocomplete="email" /></label>
        </div>
        <div class="row">
          <label>Usuario <input formControlName="nombreUsuario" autocomplete="username" /></label>
          <label>Contraseña (mín. 8) <input formControlName="contrasena" type="password" autocomplete="new-password" /></label>
        </div>
        <label class="check">
          <input type="checkbox" formControlName="aceptaTerminos" />
          <span>Declaro ser el dueño de las propiedades que publique o estar autorizado por escrito, y acepto los
            <a routerLink="/legal/terminos" target="_blank">términos</a> y la
            <a routerLink="/legal/privacidad" target="_blank">política de privacidad</a>.</span>
        </label>
        @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
        <button class="btn" type="submit" [disabled]="busy()">{{ busy() ? 'Creando...' : 'Crear cuenta' }}</button>
        <p class="muted">¿Ya tenés cuenta? <a routerLink="/ingresar">Ingresá</a></p>
      </form>
    </div>
  `,
})
export class RegisterPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly form = inject(FormBuilder).nonNullable.group({
    nombre: ['', [Validators.required, Validators.minLength(2)]],
    apellido: ['', [Validators.required, Validators.minLength(2)]],
    ci: ['', [Validators.required, Validators.pattern(/^[0-9]{5,10}(-?[0-9A-Za-z]{1,3})?$/)]],
    nit: ['', Validators.pattern(/^[0-9]{6,15}$/)],
    telefono: ['', [Validators.required, Validators.pattern(/^\+?[0-9 ]{7,20}$/)]],
    email: ['', [Validators.required, Validators.email]],
    nombreUsuario: ['', [Validators.required, Validators.pattern(/^[a-zA-Z0-9._-]{4,30}$/)]],
    contrasena: ['', [Validators.required, Validators.minLength(8)]],
    aceptaTerminos: [false, Validators.requiredTrue],
  });

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set(this.firstError());
      return;
    }
    const data = this.form.getRawValue();
    this.busy.set(true);
    this.error.set('');
    this.auth.register({ ...data, nit: data.nit || undefined }).subscribe({
      next: () => this.router.navigate(['/panel']),
      error: (e: Error) => {
        this.error.set(e.message);
        this.busy.set(false);
      },
    });
  }

  private firstError(): string {
    const c = this.form.controls;
    if (c.nombre.invalid || c.apellido.invalid) return 'Completá nombre y apellido.';
    if (c.ci.invalid) return 'CI inválido.';
    if (c.nit.invalid) return 'El NIT lleva solo números (6 a 15).';
    if (c.telefono.invalid) return 'Teléfono inválido.';
    if (c.email.invalid) return 'Email inválido.';
    if (c.nombreUsuario.invalid) return 'Usuario: 4 a 30 letras, números, punto o guion.';
    if (c.contrasena.invalid) return 'La contraseña debe tener al menos 8 caracteres.';
    return 'Tenés que aceptar los términos para continuar.';
  }
}
