import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { catchError, EMPTY, finalize } from 'rxjs';
import { ConfigStateService, CurrentUserDto, LocalizationPipe } from '@abp/ng.core';
import { ButtonComponent, Confirmation, ConfirmationService, ToasterService } from '@abp/ng.theme.shared';
import { ProfilePhotoService } from './profile-photo.service';

export type PhotoState = 'loading' | 'none' | 'loaded' | 'error';
export type PhotoFileError = 'tooLarge' | 'invalidType';

// Las mismas reglas que ProfilePhotoConsts en el servidor. El control del navegador es sólo para
// avisar rápido: el que vale es el del servidor, que mira los primeros bytes del archivo.
export const MAX_PHOTO_SIZE_IN_BYTES = 512 * 1024;
export const ALLOWED_PHOTO_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

// Subir y quitar usan el manejo de errores predeterminado de ABP, que muestra el mensaje del servidor;
// acá sólo se evita que el error quede como "no manejado".
const ignoreHandledError = () => EMPTY;

/**
 * RF-02: "Mi perfil". El nombre y el correo se editan en la pantalla de ABP (/account/manage);
 * acá se agrega la foto opcional.
 */
@Component({
  selector: 'app-profile',
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ButtonComponent, LocalizationPipe, RouterLink],
})
export class ProfileComponent {
  private readonly photoService = inject(ProfilePhotoService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly toaster = inject(ToasterService);
  private readonly configState = inject(ConfigStateService);

  readonly accept = ALLOWED_PHOTO_TYPES.join(',');
  readonly maxSizeInKb = MAX_PHOTO_SIZE_IN_BYTES / 1024;

  readonly currentUser = signal<CurrentUserDto | undefined>(this.configState.getOne('currentUser'));
  readonly displayName = computed(() => {
    const user = this.currentUser();
    const fullName = [user?.name, user?.surName].filter(Boolean).join(' ');
    return fullName || user?.userName || '';
  });
  readonly initial = computed(() => this.displayName().charAt(0).toUpperCase() || '?');

  readonly state = signal<PhotoState>('loading');
  readonly photoUrl = signal<string | null>(null);
  readonly selectedFile = signal<File | null>(null);
  readonly fileError = signal<PhotoFileError | null>(null);
  readonly busy = signal(false);

  constructor() {
    // La URL del Blob ocupa memoria hasta que se libera: al salir de la pantalla, se libera.
    inject(DestroyRef).onDestroy(() => this.setPhotoUrl(null));
    this.loadPhoto();
  }

  loadPhoto(): void {
    this.state.set('loading');
    this.photoService
      .get({ skipHandleError: true })
      .pipe(
        catchError((error: HttpErrorResponse) => {
          // 404 = el usuario no tiene foto: es un estado válido (RF-02, foto opcional).
          this.setPhotoUrl(null);
          this.state.set(error?.status === 404 ? 'none' : 'error');
          return EMPTY;
        }),
      )
      .subscribe(blob => {
        this.setPhotoUrl(URL.createObjectURL(blob));
        this.state.set('loaded');
      });
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    this.fileError.set(null);
    this.selectedFile.set(null);

    if (!file) {
      return;
    }

    const error = validatePhotoFile(file);
    if (error) {
      this.fileError.set(error);
      input.value = '';
      return;
    }

    this.selectedFile.set(file);
  }

  upload(): void {
    const file = this.selectedFile();
    if (!file || this.busy()) {
      return;
    }

    this.busy.set(true);
    this.photoService
      .upload(file)
      .pipe(
        catchError(ignoreHandledError),
        finalize(() => this.busy.set(false)),
      )
      .subscribe(() => {
        this.selectedFile.set(null);
        this.toaster.success('::Profile:PhotoSaved');
        this.loadPhoto();
      });
  }

  remove(): void {
    this.confirmation
      .warn('::Profile:RemovePhotoConfirmation', '::Pantry:AreYouSure')
      .subscribe(status => {
        if (status !== Confirmation.Status.confirm) {
          return;
        }

        this.busy.set(true);
        this.photoService
          .delete()
          .pipe(
            catchError(ignoreHandledError),
            finalize(() => this.busy.set(false)),
          )
          .subscribe(() => {
            this.setPhotoUrl(null);
            this.state.set('none');
            this.toaster.success('::Profile:PhotoRemoved');
          });
      });
  }

  private setPhotoUrl(url: string | null): void {
    const previous = this.photoUrl();
    if (previous) {
      URL.revokeObjectURL(previous);
    }
    this.photoUrl.set(url);
  }
}

export function validatePhotoFile(file: File): PhotoFileError | null {
  if (file.size > MAX_PHOTO_SIZE_IN_BYTES) {
    return 'tooLarge';
  }
  if (!ALLOWED_PHOTO_TYPES.includes(file.type)) {
    return 'invalidType';
  }
  return null;
}
