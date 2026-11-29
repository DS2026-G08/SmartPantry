import { ComponentFixture, TestBed } from '@angular/core/testing';
import { NEVER, of, throwError } from 'rxjs';
import { LocalizationPipe } from '@abp/ng.core';
import { CoreTestingModule, LocalizationPipe as MockLocalizationPipe } from '@abp/ng.core/testing';
import { ThemeSharedTestingModule } from '@abp/ng.theme.shared/testing';
import {
  ExternalApiCallResult,
  ExternalApiCallType,
  IntegrationMetricsDto,
  IntegrationMetricsPeriod,
  IntegrationMetricsService,
} from '../proxy/integration-metrics';
import { IntegrationMetricsComponent } from './integration-metrics.component';

// El servicio del proxy se reemplaza por un mock: las pruebas no dependen de la red.
describe('IntegrationMetricsComponent', () => {
  let fixture: ComponentFixture<IntegrationMetricsComponent>;
  let component: IntegrationMetricsComponent;
  let metricsService: jasmine.SpyObj<IntegrationMetricsService>;

  const metrics: IntegrationMetricsDto = {
    period: IntegrationMetricsPeriod.Last7Days,
    totalCalls: 5,
    errorCalls: 2,
    errorRate: 40,
    rateLimitedCalls: 1,
    averageDurationMs: 3130,
    maxDurationMs: 15000,
    byType: [
      { type: ExternalApiCallType.Barcode, calls: 2, errors: 0, averageDurationMs: 150 },
      { type: ExternalApiCallType.TextSearch, calls: 3, errors: 2, averageDurationMs: 5117 },
    ],
    byResult: [
      { result: ExternalApiCallResult.Success, calls: 2 },
      { result: ExternalApiCallResult.RateLimited, calls: 1 },
    ],
    byDay: [
      { date: '2026-11-28', calls: 1, errors: 0 },
      { date: '2026-11-29', calls: 4, errors: 2 },
    ],
    recentErrors: [
      {
        creationTime: '2026-11-29T10:15:00',
        type: ExternalApiCallType.TextSearch,
        result: ExternalApiCallResult.RateLimited,
        httpStatusCode: 429,
        durationMs: 50,
      },
    ],
  };

  function setup() {
    TestBed.configureTestingModule({
      imports: [CoreTestingModule.withConfig(), ThemeSharedTestingModule.withConfig(), IntegrationMetricsComponent],
      providers: [{ provide: IntegrationMetricsService, useValue: metricsService }],
    });
    // El pipe de prueba devuelve la clave: así se verifica qué texto localizado se muestra.
    TestBed.overrideComponent(IntegrationMetricsComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [MockLocalizationPipe] },
    });

    fixture = TestBed.createComponent(IntegrationMetricsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  function query(testId: string): HTMLElement | null {
    return fixture.nativeElement.querySelector(`[data-test="${testId}"]`);
  }

  function queryAll(testId: string): HTMLElement[] {
    return Array.from(fixture.nativeElement.querySelectorAll(`[data-test="${testId}"]`));
  }

  beforeEach(() => {
    metricsService = jasmine.createSpyObj<IntegrationMetricsService>('IntegrationMetricsService', ['get']);
  });

  it('muestra la carga y consulta los últimos 7 días por defecto', () => {
    metricsService.get.and.returnValue(NEVER);
    setup();

    expect(component.state()).toBe('loading');
    expect(query('metrics-loading')).not.toBeNull();
    expect(metricsService.get).toHaveBeenCalledWith(
      { period: IntegrationMetricsPeriod.Last7Days },
      { skipHandleError: true },
    );
    expect(query('metrics-privacy')?.textContent).toContain('::Metrics:PrivacyNotice');
  });

  it('muestra los totales, las tablas y los últimos errores', () => {
    metricsService.get.and.returnValue(of(metrics));
    setup();

    expect(query('metrics-total')?.textContent).toContain('5');
    expect(query('metrics-error-rate')?.textContent).toContain('40 %');
    expect(query('metrics-rate-limited')?.textContent).toContain('1');
    expect(query('metrics-by-type')?.textContent).toContain('::Enum:ExternalApiCallType.TextSearch');
    expect(query('metrics-by-result')?.textContent).toContain('::Enum:ExternalApiCallResult.RateLimited');

    const errors = queryAll('metrics-recent-error');
    expect(errors.length).toBe(1);
    expect(errors[0].textContent).toContain('429');
    expect(query('metrics-no-errors')).toBeNull();
  });

  it('dibuja una barra por día, proporcional al día con más llamadas, sin correr la fecha por la zona horaria', () => {
    metricsService.get.and.returnValue(of(metrics));
    setup();

    const days = queryAll('metrics-day');
    expect(days.length).toBe(2);
    expect(days[0].textContent).toContain('28/11');
    expect(days[1].textContent).toContain('29/11');
    expect(component.barWidth(4)).toBe(100);
    expect(component.barWidth(1)).toBe(25);
  });

  it('vuelve a consultar al cambiar el período y no repite la consulta si es el mismo', () => {
    metricsService.get.and.returnValue(of(metrics));
    setup();

    component.selectPeriod(IntegrationMetricsPeriod.Last7Days);
    expect(metricsService.get).toHaveBeenCalledTimes(1);

    (query(`metrics-period-${IntegrationMetricsPeriod.Last30Days}`) as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(metricsService.get).toHaveBeenCalledTimes(2);
    expect(metricsService.get.calls.mostRecent().args[0]).toEqual({ period: IntegrationMetricsPeriod.Last30Days });
    expect(component.period()).toBe(IntegrationMetricsPeriod.Last30Days);
  });

  it('avisa cuando no hubo llamadas en el período', () => {
    metricsService.get.and.returnValue(of({ ...metrics, totalCalls: 0, byType: [], byResult: [], recentErrors: [] }));
    setup();

    expect(query('metrics-empty')?.textContent).toContain('::Metrics:Empty');
    expect(query('metrics-summary')).toBeNull();
  });

  it('muestra el error y permite reintentar', () => {
    metricsService.get.and.returnValue(throwError(() => new Error('403')));
    setup();
    expect(query('metrics-error')).not.toBeNull();

    metricsService.get.and.returnValue(of(metrics));
    (query('metrics-retry') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(component.state()).toBe('loaded');
    expect(query('metrics-summary')).not.toBeNull();
  });
});
