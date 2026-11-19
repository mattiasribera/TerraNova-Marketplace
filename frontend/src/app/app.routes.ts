import { Routes } from '@angular/router';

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
  { path: '**', redirectTo: '' },
];
