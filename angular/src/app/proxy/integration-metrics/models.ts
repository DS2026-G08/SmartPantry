import type { ExternalApiCallType } from './external-api-call-type.enum';
import type { ExternalApiCallResult } from './external-api-call-result.enum';
import type { IntegrationMetricsPeriod } from './integration-metrics-period.enum';

export interface ExternalApiCallDto {
  creationTime?: string;
  type?: ExternalApiCallType;
  result?: ExternalApiCallResult;
  httpStatusCode?: number | null;
  durationMs?: number;
}

export interface GetIntegrationMetricsInput {
  period?: IntegrationMetricsPeriod;
}

export interface IntegrationMetricsByDayDto {
  date?: string;
  calls?: number;
  errors?: number;
}

export interface IntegrationMetricsByResultDto {
  result?: ExternalApiCallResult;
  calls?: number;
}

export interface IntegrationMetricsByTypeDto {
  type?: ExternalApiCallType;
  calls?: number;
  errors?: number;
  averageDurationMs?: number;
}

export interface IntegrationMetricsDto {
  period?: IntegrationMetricsPeriod;
  from?: string;
  to?: string;
  totalCalls?: number;
  errorCalls?: number;
  errorRate?: number;
  rateLimitedCalls?: number;
  averageDurationMs?: number | null;
  maxDurationMs?: number | null;
  byType?: IntegrationMetricsByTypeDto[];
  byResult?: IntegrationMetricsByResultDto[];
  byDay?: IntegrationMetricsByDayDto[];
  recentErrors?: ExternalApiCallDto[];
}
