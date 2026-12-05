import { mapEnumToOptions } from '@abp/ng.core';

export enum ExternalApiCallResult {
  Success = 0,
  NotFound = 1,
  RateLimited = 2,
  HttpError = 3,
  Timeout = 4,
  ConnectionError = 5,
  InvalidResponse = 6,
}

export const externalApiCallResultOptions = mapEnumToOptions(ExternalApiCallResult);
