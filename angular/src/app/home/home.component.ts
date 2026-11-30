import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService, LocalizationPipe, PermissionDirective } from '@abp/ng.core';

export interface HomeShortcut {
  path: string;
  title: string;
  description: string;
  icon: string;
  testId: string;
}

/**
 * Portada de SmartPantry: accesos a las pantallas principales y, siempre visibles, la leyenda de
 * Open Food Facts y el aviso de que la aplicación no ofrece consejo médico (regla 1 y RNF de Ética).
 */
@Component({
  selector: 'app-home',
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [LocalizationPipe, PermissionDirective, RouterLink],
})
export class HomeComponent {
  private readonly authService = inject(AuthService);

  // Mismas pantallas que el menú: sólo requieren sesión, igual que en route.provider.ts.
  readonly shortcuts: HomeShortcut[] = [
    {
      path: '/pantry',
      title: '::Menu:MyPantry',
      description: '::Home:PantryDescription',
      icon: 'fas fa-box-open',
      testId: 'home-shortcut-pantry',
    },
    {
      path: '/products',
      title: '::Menu:Products',
      description: '::Home:ProductsDescription',
      icon: 'fas fa-search',
      testId: 'home-shortcut-products',
    },
    {
      path: '/preferences',
      title: '::Menu:Preferences',
      description: '::Home:PreferencesDescription',
      icon: 'fas fa-sliders-h',
      testId: 'home-shortcut-preferences',
    },
  ];

  get hasLoggedIn(): boolean {
    return this.authService.isAuthenticated;
  }

  login(): void {
    this.authService.navigateToLogin();
  }
}
