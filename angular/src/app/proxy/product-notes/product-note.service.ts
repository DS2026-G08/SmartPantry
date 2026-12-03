import type { ProductNoteDto, UpdateProductNoteDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ProductNoteService {
  private restService = inject(RestService);
  apiName = 'Default';
  

  delete = (productId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: '/api/app/product-note',
      params: { productId },
    },
    { apiName: this.apiName,...config });
  

  get = (productId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ProductNoteDto>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: '/api/app/product-note',
      params: { productId },
    },
    { apiName: this.apiName,...config });
  

  update = (productId: string, input: UpdateProductNoteDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ProductNoteDto>({
      method: 'PUT',
      headers: { Accept: 'application/json' },
      url: '/api/app/product-note',
      params: { productId },
      body: input,
    },
    { apiName: this.apiName,...config });
}