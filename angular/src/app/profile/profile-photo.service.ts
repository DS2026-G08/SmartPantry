import { inject, Injectable } from '@angular/core';
import { Rest, RestService } from '@abp/ng.core';
import { Observable } from 'rxjs';

export const PROFILE_PHOTO_URL = '/api/app/profile-photo';

/**
 * RF-02: foto de perfil del usuario actual. Se escribe a mano en lugar de usar `abp generate-proxy`,
 * porque el proxy generado no arma bien la subida multipart ni pide la respuesta como Blob.
 * RestService usa HttpClient, así que las peticiones llevan el token (un <img src> directo no lo manda
 * y respondería 401).
 */
@Injectable({ providedIn: 'root' })
export class ProfilePhotoService {
  private readonly rest = inject(RestService);
  readonly apiName = 'Default';

  /** La foto como Blob. Sin foto el servidor responde 404, que la pantalla trata como "sin foto". */
  get(config?: Partial<Rest.Config>): Observable<Blob> {
    return this.rest.request<void, Blob>(
      { method: 'GET', url: PROFILE_PHOTO_URL, responseType: 'blob' },
      { apiName: this.apiName, ...config },
    );
  }

  /** Sube o reemplaza la foto. El campo se llama "file", como el parámetro de UploadAsync. */
  upload(file: File, config?: Partial<Rest.Config>): Observable<void> {
    const body = new FormData();
    body.append('file', file, file.name);
    return this.rest.request<FormData, void>(
      { method: 'POST', url: `${PROFILE_PHOTO_URL}/upload`, body },
      { apiName: this.apiName, ...config },
    );
  }

  delete(config?: Partial<Rest.Config>): Observable<void> {
    return this.rest.request<void, void>({ method: 'DELETE', url: PROFILE_PHOTO_URL }, { apiName: this.apiName, ...config });
  }
}
