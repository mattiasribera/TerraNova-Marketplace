import { Routes } from '@angular/router';
import { roleGuard } from './core/auth.guard';

export const routes: Routes = [
  {
    path: '',
    title: 'TerraNova - Casas, departamentos y terrenos en Santa Cruz',
    loadComponent: () => import('./features/home/home.page').then((m) => m.HomePage),
  },
  {
    path: 'propiedades',
    title: 'Propiedades en venta y alquiler | TerraNova',
    loadComponent: () => import('./features/catalog/catalog.page').then((m) => m.CatalogPage),
  },
  {
    path: 'propiedad/:id',
    loadComponent: () => import('./features/property/property.page').then((m) => m.PropertyPage),
  },
  {
    path: 'planes',
    title: 'Planes para publicar | TerraNova',
    loadComponent: () => import('./features/plans/plans.page').then((m) => m.PlansPage),
  },
  {
    path: 'legal/terminos',
    title: 'Términos y condiciones | TerraNova',
    loadComponent: () => import('./features/legal/legal-pages').then((m) => m.TermsPage),
  },
  {
    path: 'legal/privacidad',
    title: 'Política de privacidad | TerraNova',
    loadComponent: () => import('./features/legal/legal-pages').then((m) => m.PrivacyPage),
  },
  {
    path: 'legal/impuestos',
    title: 'Guía de impuestos y trámites | TerraNova',
    loadComponent: () => import('./features/legal/legal-pages').then((m) => m.TaxesPage),
  },
  {
    path: 'ingresar',
    title: 'Ingresar | TerraNova',
    loadComponent: () => import('./features/auth/auth-pages').then((m) => m.LoginPage),
  },
  {
    path: 'registro',
    title: 'Crear cuenta | TerraNova',
    loadComponent: () => import('./features/auth/auth-pages').then((m) => m.RegisterPage),
  },
  {
    path: 'panel',
    title: 'Mi panel | TerraNova',
    canActivate: [roleGuard()],
    loadComponent: () => import('./features/panel/panel-layout').then((m) => m.PanelLayout),
    children: [
      {
        path: '',
        pathMatch: 'full',
        canActivate: [roleGuard('Anunciante')],
        loadComponent: () => import('./features/panel/dashboard.page').then((m) => m.DashboardPage),
      },
      {
        path: 'propiedades',
        canActivate: [roleGuard('Anunciante')],
        loadComponent: () => import('./features/panel/listings.page').then((m) => m.ListingsPage),
      },
      {
        path: 'propiedades/nueva',
        canActivate: [roleGuard('Anunciante')],
        loadComponent: () => import('./features/panel/listing-form.page').then((m) => m.ListingFormPage),
      },
      {
        path: 'propiedades/:id',
        canActivate: [roleGuard('Anunciante')],
        loadComponent: () => import('./features/panel/listing-form.page').then((m) => m.ListingFormPage),
      },
      {
        path: 'consultas',
        loadComponent: () => import('./features/panel/inquiries.page').then((m) => m.InquiriesPage),
      },
      {
        path: 'plan',
        canActivate: [roleGuard('Anunciante')],
        loadComponent: () => import('./features/panel/plan.page').then((m) => m.PlanPage),
      },
      {
        path: 'admin',
        pathMatch: 'full',
        canActivate: [roleGuard('Admin')],
        loadComponent: () => import('./features/panel/admin/summary.page').then((m) => m.AdminSummaryPage),
      },
      {
        path: 'admin/anunciantes',
        canActivate: [roleGuard('Admin')],
        loadComponent: () => import('./features/panel/admin/advertisers.page').then((m) => m.AdminAdvertisersPage),
      },
      {
        path: 'admin/anunciantes/:id',
        canActivate: [roleGuard('Admin')],
        loadComponent: () =>
          import('./features/panel/admin/advertiser-detail.page').then((m) => m.AdminAdvertiserDetailPage),
      },
      {
        path: 'admin/documentos',
        canActivate: [roleGuard('Admin')],
        loadComponent: () => import('./features/panel/admin/documents.page').then((m) => m.AdminDocumentsPage),
      },
      {
        path: 'admin/verificaciones',
        canActivate: [roleGuard('Admin')],
        loadComponent: () => import('./features/panel/admin-pages').then((m) => m.VerificationsPage),
      },
      {
        path: 'admin/pagos',
        canActivate: [roleGuard('Admin')],
        loadComponent: () => import('./features/panel/admin-pages').then((m) => m.PaymentsPage),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
