import { mapEnumToOptions } from '@abp/ng.core';

export enum IntegrationMetricsPeriod {
  Last24Hours = 0,
  Last7Days = 1,
  Last30Days = 2,
}

export const integrationMetricsPeriodOptions = mapEnumToOptions(IntegrationMetricsPeriod);
