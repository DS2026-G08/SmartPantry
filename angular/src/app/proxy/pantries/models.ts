import type { EntityDto, PagedResultRequestDto } from '@abp/ng.core';
import type { PantryItemStatus } from './pantry-item-status.enum';
import type { ExpirationStatus } from './expiration-status.enum';
import type { PreferenceEvaluationDto } from '../preferences/models';

export interface CreatePantryItemDto extends UpdatePantryItemDto {
  productId?: string;
}

export interface GetPantryItemListDto extends PagedResultRequestDto {
  includeConsumed?: boolean;
  onlyExpiring?: boolean;
}

export interface PantryExpirationSummaryDto {
  expiredCount?: number;
  expiringSoonCount?: number;
  okCount?: number;
  noExpirationDateCount?: number;
  thresholdDays?: number;
}

export interface PantryItemDto extends EntityDto<string> {
  productId?: string;
  productName?: string;
  productBrand?: string | null;
  status?: PantryItemStatus;
  expirationDate?: string | null;
  quantity?: number | null;
  unit?: string | null;
  expirationStatus?: ExpirationStatus;
  daysUntilExpiration?: number | null;
  preferenceWarning?: PreferenceEvaluationDto | null;
  note?: string | null;
}

export interface UpdatePantryItemDto {
  quantity?: number | null;
  unit?: string | null;
  expirationDate?: string | null;
}
