import { mapEnumToOptions } from '@abp/ng.core';

export enum ExternalApiCallType {
  Barcode = 0,
  TextSearch = 1,
}

export const externalApiCallTypeOptions = mapEnumToOptions(ExternalApiCallType);
