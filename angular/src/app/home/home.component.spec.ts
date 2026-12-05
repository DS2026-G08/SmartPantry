import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import {
  AuthService,
  DefaultQueueManager,
  LocalizationPipe,
  PermissionService,
  QUEUE_MANAGER,
} from '@abp/ng.core';
import { CoreTestingModule, LocalizationPipe as MockLocalizationPipe } from '@abp/ng.core/testing';
import { HomeComponent } from './home.component';

describe('HomeComponent', () => {
  let fixture: ComponentFixture<HomeComponent>;
  let authService: jasmine.SpyObj<AuthService>;
  let permissionService: jasmine.SpyObj<PermissionService>;

  function setup(isAuthenticated: boolean, canSeeMetrics = false) {
    authService = jasmine.createSpyObj<AuthService>('AuthService', ['navigateToLogin'], { isAuthenticated });
    permissionService = jasmine.createSpyObj<PermissionService>('PermissionService', [
      'getGrantedPolicy$',
      'getGrantedPolicy',
    ]);
    permissionService.getGrantedPolicy$.and.returnValue(of(canSeeMetrics));
    permissionService.getGrantedPolicy.and.returnValue(canSeeMetrics);

    TestBed.configureTestingModule({
      imports: [CoreTestingModule.withConfig(), HomeComponent],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: authService },
        { provide: PermissionService, useValue: permissionService },
        // *abpPermission usa la cola de ABP, que en la app la registra provideAbpCore.
        { provide: QUEUE_MANAGER, useClass: DefaultQueueManager },
      ],
    });
    // El pipe de prueba devuelve la clave: así se verifica qué texto localizado se muestra.
    TestBed.overrideComponent(HomeComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [MockLocalizationPipe] },
    });

    fixture = TestBed.createComponent(HomeComponent);
    fixture.detectChanges();
  }

  function query(testId: string): HTMLElement | null {
    return fixture.nativeElement.querySelector(`[data-test="${testId}"]`);
  }

  it('sin sesión invita a iniciar sesión y no muestra accesos', () => {
    setup(false);

    expect(query('home-login-prompt')).not.toBeNull();
    expect(query('home-shortcuts')).toBeNull();

    (query('home-login') as HTMLButtonElement).click();
    expect(authService.navigateToLogin).toHaveBeenCalled();
  });

  it('con sesión muestra los accesos a despensa, productos y preferencias', () => {
    setup(true);

    expect(query('home-login-prompt')).toBeNull();
    expect(query('home-shortcut-pantry')?.getAttribute('href')).toBe('/pantry');
    expect(query('home-shortcut-products')?.getAttribute('href')).toBe('/products');
    expect(query('home-shortcut-preferences')?.getAttribute('href')).toBe('/preferences');
  });

  it('muestra el acceso a métricas sólo con el permiso del administrador', () => {
    setup(true, false);
    expect(query('home-shortcut-metrics')).toBeNull();

    TestBed.resetTestingModule();
    setup(true, true);
    expect(query('home-shortcut-metrics')?.getAttribute('href')).toBe('/admin/integration-metrics');
  });

  it('muestra siempre la leyenda de Open Food Facts y el aviso de que no es consejo médico', () => {
    setup(false);

    const notice = query('home-notice')?.textContent ?? '';
    expect(notice).toContain('::Product:SourceNotice');
    expect(notice).toContain('::Warning:Disclaimer');
  });
});
