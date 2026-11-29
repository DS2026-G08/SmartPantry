import { ConfigStateService, RoutesService, eLayoutType } from '@abp/ng.core';
import { eThemeSharedRouteNames } from '@abp/ng.theme.shared';
import { inject, provideAppInitializer } from '@angular/core';
export const APP_ROUTE_PROVIDER = [
  provideAppInitializer(() => {
    configureRoutes();
  }),
];

const MY_PANTRY_MENU = '::Menu:MyPantry';
const PRODUCTS_MENU = '::Menu:Products';
const PREFERENCES_MENU = '::Menu:Preferences';

function configureRoutes() {
  const routes = inject(RoutesService);
  const configState = inject(ConfigStateService);
  routes.add([
      {
        path: '/',
        name: '::Menu:Home',
        iconClass: 'fas fa-home',
        order: 1,
        layout: eLayoutType.application,
      },
      {
        // Registrar el menú no crea la ruta: la ruta /pantry está en app.routes.ts.
        path: '/pantry',
        name: MY_PANTRY_MENU,
        iconClass: 'fas fa-box-open',
        order: 2,
        layout: eLayoutType.application,
      },
      {
        path: '/products',
        name: PRODUCTS_MENU,
        iconClass: 'fas fa-search',
        order: 3,
        layout: eLayoutType.application,
      },
      {
        path: '/preferences',
        name: PREFERENCES_MENU,
        iconClass: 'fas fa-sliders-h',
        order: 4,
        layout: eLayoutType.application,
      },
      {
        // HU-05: requiredPolicy oculta el menú a quien no tiene el permiso.
        path: '/admin/integration-metrics',
        name: '::Menu:IntegrationMetrics',
        parentName: eThemeSharedRouteNames.Administration,
        iconClass: 'fas fa-chart-bar',
        layout: eLayoutType.application,
        requiredPolicy: 'SmartPantry.IntegrationMetrics',
      },
      {
        path: '/books',
        name: '::Menu:Books',
        iconClass: 'fas fa-book',
        layout: eLayoutType.application,
        requiredPolicy: 'SmartPantry.Books',
      },
      {
        path: '/authors',
        name: '::Menu:Authors',
        iconClass: 'fas fa-user-edit',
        layout: eLayoutType.application,
        requiredPolicy: 'SmartPantry.Authors',
      },
  ]);

  // "Mi despensa", "Buscar productos" y "Mis preferencias" no requieren un permiso, sólo sesión:
  // se muestran únicamente a usuarios autenticados.
  configState.getDeep$('currentUser.isAuthenticated').subscribe((isAuthenticated: boolean) => {
    routes.patch(MY_PANTRY_MENU, { invisible: !isAuthenticated });
    routes.patch(PRODUCTS_MENU, { invisible: !isAuthenticated });
    routes.patch(PREFERENCES_MENU, { invisible: !isAuthenticated });
  });
}
