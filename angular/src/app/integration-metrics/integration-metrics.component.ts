import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { catchError, EMPTY, Subject, switchMap, tap } from 'rxjs';
import { LocalizationPipe } from '@abp/ng.core';
import {
  ExternalApiCallResult,
  ExternalApiCallType,
  IntegrationMetricsDto,
  IntegrationMetricsPeriod,
  IntegrationMetricsService,
} from '../proxy/integration-metrics';

export type MetricsLoadState = 'loading' | 'error' | 'loaded';

/**
 * HU-05: métricas de las llamadas a Open Food Facts para el administrador. La ruta y el menú exigen el
 * permiso SmartPantry.IntegrationMetrics; el servidor lo vuelve a exigir (403 sin él).
 */
@Component({
  selector: 'app-integration-metrics',
  templateUrl: './integration-metrics.component.html',
  styleUrl: './integration-metrics.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, LocalizationPipe],
})
export class IntegrationMetricsComponent {
  private readonly metricsService = inject(IntegrationMetricsService);
  private readonly reload$ = new Subject<void>();

  readonly periods = [
    IntegrationMetricsPeriod.Last24Hours,
    IntegrationMetricsPeriod.Last7Days,
    IntegrationMetricsPeriod.Last30Days,
  ];

  readonly period = signal(IntegrationMetricsPeriod.Last7Days);
  readonly state = signal<MetricsLoadState>('loading');
  readonly metrics = signal<IntegrationMetricsDto | null>(null);

  readonly isEmpty = computed(() => (this.metrics()?.totalCalls ?? 0) === 0);

  /** Referencia para el largo de las barras por día; nunca 0 para no dividir por cero. */
  readonly maxDayCalls = computed(() => Math.max(1, ...(this.metrics()?.byDay ?? []).map(d => d.calls ?? 0)));

  constructor() {
    // switchMap: si se cambia de período antes de que llegue la respuesta anterior, ésta se descarta.
    this.reload$
      .pipe(
        tap(() => this.state.set('loading')),
        switchMap(() =>
          // skipHandleError: la pantalla muestra su propio estado de error con "Reintentar".
          this.metricsService.get({ period: this.period() }, { skipHandleError: true }).pipe(
            catchError(() => {
              this.state.set('error');
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe(metrics => {
        this.metrics.set(metrics);
        this.state.set('loaded');
      });

    this.load();
  }

  load() {
    this.reload$.next();
  }

  selectPeriod(period: IntegrationMetricsPeriod) {
    if (period === this.period()) {
      return;
    }

    this.period.set(period);
    this.load();
  }

  periodKey(period: IntegrationMetricsPeriod): string {
    return '::Metrics:Period:' + IntegrationMetricsPeriod[period];
  }

  typeKey(type: ExternalApiCallType | undefined): string {
    return '::Enum:ExternalApiCallType.' + ExternalApiCallType[type ?? ExternalApiCallType.Barcode];
  }

  resultKey(result: ExternalApiCallResult | undefined): string {
    return '::Enum:ExternalApiCallResult.' + ExternalApiCallResult[result ?? ExternalApiCallResult.Success];
  }

  barWidth(calls: number | undefined): number {
    return ((calls ?? 0) / this.maxDayCalls()) * 100;
  }

  /**
   * El servidor manda el día como "2026-11-29". No se usa DatePipe porque interpretaría esa fecha
   * como medianoche UTC y en Argentina mostraría el día anterior.
   */
  formatDay(date: string | undefined): string {
    const [year, month, day] = (date ?? '').split('-');
    return day && month ? `${day}/${month}` : (year ?? '');
  }
}
