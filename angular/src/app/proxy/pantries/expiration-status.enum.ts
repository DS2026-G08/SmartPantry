import { mapEnumToOptions } from '@abp/ng.core';

export enum ExpirationStatus {
  NoExpirationDate = 1,
  Ok = 2,
  ExpiringSoon = 3,
  Expired = 4,
  NotApplicable = 5,
}

export const expirationStatusOptions = mapEnumToOptions(ExpirationStatus);
