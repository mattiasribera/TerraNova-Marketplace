import { Component, DestroyRef, inject, input, OnDestroy, OnInit, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DOCUMENT_TYPE_LABELS, PropertyDocument } from '../core/panel.models';
import { PanelService } from '../core/panel.service';

/**
 * Overlay that shows the watermarked copy of a private document.
 * The image is fetched as a blob (the auth interceptor adds the token) and
 * its object URL is revoked when the viewer closes.
 */
@Component({
  selector: 'app-document-viewer',
  host: { '(document:keydown.escape)': 'close()' },
  template: `
    <div class="backdrop" (click)="close()"></div>
    <div class="dialog" role="dialog" aria-modal="true" [attr.aria-label]="label()">
      <header>
        <div class="title">
          <strong>{{ label() }}</strong>
          <small class="muted">{{ document().nombreOriginal }}</small>
        </div>
        <button type="button" class="btn outline small" (click)="close()" autofocus>Cerrar</button>
      </header>
      <p class="note">Copia con marca de agua: sin validez legal</p>
      <div class="frame">
        @if (url(); as src) {
          <img [src]="src" [alt]="label()" />
        } @else if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        } @else {
          <p class="muted">Cargando documento...</p>
        }
      </div>
    </div>
  `,
  styles: `
    :host { position: fixed; inset: 0; z-index: 1000; display: grid; place-items: center; padding: 16px; }
    .backdrop { position: absolute; inset: 0; background: rgb(0 0 0 / 0.6); }
    .dialog {
      position: relative; display: grid; grid-template-rows: auto auto minmax(0, 1fr); gap: 8px;
      width: min(960px, 100%); max-height: calc(100vh - 32px); padding: 16px;
      background: var(--surface); border-radius: 12px; overflow: hidden;
    }
    header { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; }
    .title { display: grid; min-width: 0; }
    .title small { overflow-wrap: anywhere; }
    .note { margin: 0; padding: 6px 10px; border-radius: 8px; background: #fff3cd; color: #5c4400; font-size: 14px; }
    .frame { min-height: 120px; overflow: auto; display: grid; place-items: center; }
    .frame img { max-width: 100%; height: auto; display: block; }
  `,
})
export class DocumentViewer implements OnInit, OnDestroy {
  readonly document = input.required<PropertyDocument>();
  readonly closed = output<void>();

  private readonly panel = inject(PanelService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly url = signal<string | null>(null);
  protected readonly error = signal('');

  protected label(): string {
    return DOCUMENT_TYPE_LABELS[this.document().tipo] ?? this.document().tipo;
  }

  ngOnInit(): void {
    this.panel.viewDocument(this.document().id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (blob) => this.url.set(URL.createObjectURL(blob)),
      error: (e: Error) => this.error.set(e.message),
    });
  }

  ngOnDestroy(): void {
    const url = this.url();
    if (url) URL.revokeObjectURL(url);
  }

  protected close(): void {
    this.closed.emit();
  }
}
