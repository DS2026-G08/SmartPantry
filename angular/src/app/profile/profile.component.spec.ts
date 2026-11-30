import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { NEVER, of, throwError } from 'rxjs';
import { ConfigStateService, LocalizationPipe, RestService } from '@abp/ng.core';
import { CoreTestingModule, LocalizationPipe as MockLocalizationPipe } from '@abp/ng.core/testing';
import { Confirmation, ConfirmationService, ToasterService } from '@abp/ng.theme.shared';
import { ThemeSharedTestingModule } from '@abp/ng.theme.shared/testing';
import { MAX_PHOTO_SIZE_IN_BYTES, ProfileComponent } from './profile.component';
import { ProfilePhotoService } from './profile-photo.service';

// El servicio de la foto se reemplaza por un mock: las pruebas no dependen de la red.
describe('ProfileComponent', () => {
  let fixture: ComponentFixture<ProfileComponent>;
  let component: ProfileComponent;
  let photoService: jasmine.SpyObj<ProfilePhotoService>;
  let confirmation: jasmine.SpyObj<ConfirmationService>;
  let toaster: jasmine.SpyObj<ToasterService>;

  const notFound = () => throwError(() => new HttpErrorResponse({ status: 404 }));

  function setup() {
    TestBed.configureTestingModule({
      imports: [CoreTestingModule.withConfig(), ThemeSharedTestingModule.withConfig(), ProfileComponent],
      providers: [
        provideRouter([]),
        { provide: ProfilePhotoService, useValue: photoService },
        { provide: ConfirmationService, useValue: confirmation },
        { provide: ToasterService, useValue: toaster },
      ],
    });
    // El pipe de prueba devuelve la clave: así se verifica qué texto localizado se muestra.
    TestBed.overrideComponent(ProfileComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [MockLocalizationPipe] },
    });
    spyOn(TestBed.inject(ConfigStateService), 'getOne').and.returnValue({
      isAuthenticated: true,
      userName: 'valen',
      name: 'Valentina',
      email: 'valen@example.com',
    } as never);

    fixture = TestBed.createComponent(ProfileComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  function query(testId: string): HTMLElement | null {
    return fixture.nativeElement.querySelector(`[data-test="${testId}"]`);
  }

  function selectFile(file: File) {
    const input = query('profile-photo-input') as HTMLInputElement;
    const transfer = new DataTransfer();
    transfer.items.add(file);
    input.files = transfer.files;
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  }

  function image(type: string, size = 10, name = 'foto'): File {
    return new File([new Uint8Array(size)], name, { type });
  }

  beforeEach(() => {
    photoService = jasmine.createSpyObj<ProfilePhotoService>('ProfilePhotoService', ['get', 'upload', 'delete']);
    confirmation = jasmine.createSpyObj<ConfirmationService>('ConfirmationService', ['warn']);
    toaster = jasmine.createSpyObj<ToasterService>('ToasterService', ['success']);
    spyOn(URL, 'createObjectURL').and.returnValue('blob:foto');
    spyOn(URL, 'revokeObjectURL');
  });

  it('sin foto muestra el avatar con la inicial y el enlace para editar nombre y correo', () => {
    photoService.get.and.returnValue(notFound());
    setup();

    expect(query('profile-photo-initial')?.textContent?.trim()).toBe('V');
    expect(query('profile-photo-image')).toBeNull();
    expect(query('profile-photo-remove')).toBeNull();
    expect(query('profile-manage-account')?.getAttribute('href')).toBe('/account/manage');
  });

  it('pide la foto con el token (HttpClient) y la muestra como URL de Blob', () => {
    photoService.get.and.returnValue(of(new Blob(['x'], { type: 'image/png' })));
    setup();

    expect(photoService.get).toHaveBeenCalledWith({ skipHandleError: true });
    expect((query('profile-photo-image') as HTMLImageElement).src).toBe('blob:foto');
  });

  it('un archivo de más de 512 KB no llama al servidor', () => {
    photoService.get.and.returnValue(notFound());
    setup();

    selectFile(image('image/jpeg', MAX_PHOTO_SIZE_IN_BYTES + 1));
    (query('profile-photo-upload')?.querySelector('button') as HTMLButtonElement).click();

    expect(query('profile-photo-too-large')).not.toBeNull();
    expect(component.selectedFile()).toBeNull();
    expect(photoService.upload).not.toHaveBeenCalled();
  });

  it('un archivo que no es imagen no llama al servidor', () => {
    photoService.get.and.returnValue(notFound());
    setup();

    selectFile(image('text/plain', 10, 'foto.txt'));
    component.upload();

    expect(query('profile-photo-invalid-type')).not.toBeNull();
    expect(photoService.upload).not.toHaveBeenCalled();
  });

  it('sube la foto elegida y vuelve a cargarla', () => {
    photoService.get.and.returnValues(notFound(), of(new Blob(['x'], { type: 'image/png' })));
    photoService.upload.and.returnValue(of(undefined));
    setup();

    const file = image('image/png');
    selectFile(file);
    (query('profile-photo-upload')?.querySelector('button') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(photoService.upload).toHaveBeenCalledOnceWith(file);
    expect(toaster.success).toHaveBeenCalledWith('::Profile:PhotoSaved');
    expect(query('profile-photo-image')).not.toBeNull();
  });

  it('la subida manda un FormData con el campo "file"', () => {
    const rest = jasmine.createSpyObj('RestService', ['request']);
    rest.request.and.returnValue(of(undefined));
    // Se prueba el servicio real con un RestService falso.
    TestBed.configureTestingModule({ providers: [{ provide: RestService, useValue: rest }] });
    const service = TestBed.inject(ProfilePhotoService);
    const file = image('image/jpeg');

    service.upload(file).subscribe();

    const [request] = rest.request.calls.mostRecent().args;
    expect(request.method).toBe('POST');
    expect(request.url).toBe('/api/app/profile-photo/upload');
    expect(request.body instanceof FormData).toBeTrue();
    expect((request.body as FormData).get('file')).toEqual(file);
  });

  it('quitar pide confirmación y, si se cancela, no llama al servidor', () => {
    photoService.get.and.returnValue(of(new Blob(['x'])));
    confirmation.warn.and.returnValue(of(Confirmation.Status.reject));
    setup();

    (query('profile-photo-remove') as HTMLButtonElement).click();

    expect(confirmation.warn).toHaveBeenCalledWith('::Profile:RemovePhotoConfirmation', '::Pantry:AreYouSure');
    expect(photoService.delete).not.toHaveBeenCalled();
  });

  it('quitar con confirmación borra la foto, libera la URL y vuelve al avatar', () => {
    photoService.get.and.returnValue(of(new Blob(['x'])));
    photoService.delete.and.returnValue(of(undefined));
    confirmation.warn.and.returnValue(of(Confirmation.Status.confirm));
    setup();

    (query('profile-photo-remove') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(photoService.delete).toHaveBeenCalled();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:foto');
    expect(query('profile-photo-initial')).not.toBeNull();
  });

  it('si la foto no se puede cargar por otro error, ofrece reintentar', () => {
    photoService.get.and.returnValues(throwError(() => new HttpErrorResponse({ status: 500 })), NEVER);
    setup();

    expect(query('profile-photo-error')).not.toBeNull();
    (query('profile-photo-error')?.querySelector('button') as HTMLButtonElement).click();
    expect(photoService.get).toHaveBeenCalledTimes(2);
  });
});
