import { authGuard, permissionGuard } from '@abp/ng.core';
import { Routes } from '@angular/router';
export const APP_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./home/home.component').then(c => c.HomeComponent),
  },
  {
    path: 'account',
    loadChildren: () => import('@abp/ng.account').then(c => c.createRoutes()),
  },
  {
    path: 'identity',
    loadChildren: () => import('@abp/ng.identity').then(c => c.createRoutes()),
  },
  {
    path: 'setting-management',
    loadChildren: () => import('@abp/ng.setting-management').then(c => c.createRoutes()),
  },
  {
    // TP10 (RF-11): sin sesión, authGuard redirige al login de ABP.
    path: 'pantry',
    loadComponent: () => import('./pantry/pantry.component').then(c => c.PantryComponent),
    canActivate: [authGuard],
  },
  {
    // RF-05 y RF-06: búsqueda por código o por texto.
    path: 'products',
    loadComponent: () =>
      import('./products/product-search.component').then(c => c.ProductSearchComponent),
    canActivate: [authGuard],
  },
  {
    // RF-07, RF-08 y RF-10: detalle, guardado y agregar a la despensa.
    path: 'products/:barcode',
    loadComponent: () =>
      import('./products/product-detail.component').then(c => c.ProductDetailComponent),
    canActivate: [authGuard],
  },
  {
    // RF-03: preferencias alimentarias del usuario actual.
    path: 'preferences',
    loadComponent: () =>
      import('./preferences/preferences.component').then(c => c.PreferencesComponent),
    canActivate: [authGuard],
  },
  {
    // HU-05: métricas de Open Food Facts, sólo con el permiso del administrador.
    path: 'admin/integration-metrics',
    loadComponent: () =>
      import('./integration-metrics/integration-metrics.component').then(c => c.IntegrationMetricsComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartPantry.IntegrationMetrics' },
  },
  {
    path: 'books',
    loadComponent: () => import('./book/book.component').then(c => c.BookComponent),
    canActivate: [authGuard, permissionGuard],
  },
  {
    path: 'authors',
    loadComponent: () => import('./author/author.component').then(c => c.AuthorComponent),
    canActivate: [authGuard, permissionGuard],
  },
];
