import { ComponentFixture, TestBed } from '@angular/core/testing';
import { NEVER, of, throwError } from 'rxjs';
import { LocalizationPipe } from '@abp/ng.core';
import { CoreTestingModule, LocalizationPipe as MockLocalizationPipe } from '@abp/ng.core/testing';
import { Confirmation, ConfirmationService, ToasterService } from '@abp/ng.theme.shared';
import { ThemeSharedTestingModule } from '@abp/ng.theme.shared/testing';
import {
  ExpirationStatus,
  PantryExpirationSummaryDto,
  PantryItemDto,
  PantryItemService,
  PantryItemStatus,
} from '../proxy/pantries';
import { PreferenceEvaluationStatus } from '../proxy/preferences';
import { ProductNoteService } from '../proxy/product-notes';
import { PantryComponent } from './pantry.component';

// El servicio del proxy se reemplaza por un mock: las pruebas no dependen de la red.
describe('PantryComponent', () => {
  let fixture: ComponentFixture<PantryComponent>;
  let component: PantryComponent;
  let pantryItemService: jasmine.SpyObj<PantryItemService>;
  let productNoteService: jasmine.SpyObj<ProductNoteService>;
  let confirmation: jasmine.SpyObj<ConfirmationService>;
  let toaster: jasmine.SpyObj<ToasterService>;

  const milk: PantryItemDto = {
    id: 'item-1',
    productName: 'Leche',
    productBrand: 'La Serenisima',
    status: PantryItemStatus.Active,
    expirationDate: '2026-11-10',
    quantity: 2,
    unit: 'l',
  };

  const rice: PantryItemDto = {
    id: 'item-2',
    productName: 'Arroz',
    productBrand: 'Gallo',
    status: PantryItemStatus.Active,
    expirationDate: null,
    quantity: null,
    unit: null,
  };

  const emptySummary: PantryExpirationSummaryDto = {
    expiredCount: 0,
    expiringSoonCount: 0,
    okCount: 2,
    noExpirationDateCount: 1,
    thresholdDays: 3,
  };

  function setup() {
    TestBed.configureTestingModule({
      imports: [CoreTestingModule.withConfig(), ThemeSharedTestingModule.withConfig(), PantryComponent],
      providers: [
        { provide: PantryItemService, useValue: pantryItemService },
        { provide: ProductNoteService, useValue: productNoteService },
        { provide: ConfirmationService, useValue: confirmation },
        { provide: ToasterService, useValue: toaster },
      ],
    });
    // El pipe de prueba devuelve la clave: así se verifica qué texto localizado se muestra.
    TestBed.overrideComponent(PantryComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [MockLocalizationPipe] },
    });

    fixture = TestBed.createComponent(PantryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  function query(testId: string): HTMLElement | null {
    return fixture.nativeElement.querySelector(`[data-test="${testId}"]`);
  }

  beforeEach(() => {
    pantryItemService = jasmine.createSpyObj<PantryItemService>('PantryItemService', [
      'getList',
      'update',
      'consume',
      'delete',
      'getExpirationSummary',
    ]);
    pantryItemService.getExpirationSummary.and.returnValue(of(emptySummary));
    productNoteService = jasmine.createSpyObj<ProductNoteService>('ProductNoteService', ['update', 'delete']);
    confirmation = jasmine.createSpyObj<ConfirmationService>('ConfirmationService', ['warn']);
    toaster = jasmine.createSpyObj<ToasterService>('ToasterService', ['success']);
  });

  it('muestra el estado de carga y no el de lista vacía mientras la respuesta está pendiente', () => {
    pantryItemService.getList.and.returnValue(NEVER);
    setup();

    expect(component.state()).toBe('loading');
    expect(query('pantry-loading')).not.toBeNull();
    expect(query('pantry-empty')).toBeNull();
  });

  it('muestra el estado de error y permite reintentar', () => {
    pantryItemService.getList.and.returnValue(throwError(() => new Error('BackEnd detenido')));
    setup();

    expect(component.state()).toBe('error');
    expect(query('pantry-error')?.textContent).toContain('::Pantry:LoadError');
    // El listado maneja su propio error en lugar del modal global de ABP.
    expect(pantryItemService.getList.calls.mostRecent().args[1]).toEqual({ skipHandleError: true });

    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    (query('pantry-error')?.querySelector('button') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(pantryItemService.getList).toHaveBeenCalledTimes(2);
    expect(component.state()).toBe('loaded');
    expect(query('pantry-items')).not.toBeNull();
  });

  it('muestra la lista vacía con el mensaje localizado', () => {
    pantryItemService.getList.and.returnValue(of({ items: [], totalCount: 0 }));
    setup();

    expect(query('pantry-empty')?.textContent).toContain('::Pantry:Empty');
    expect(query('pantry-items')).toBeNull();
  });

  it('muestra los ítems y comunica los datos faltantes sin inventar valores', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk, rice], totalCount: 2 }));
    setup();

    const rows = fixture.nativeElement.querySelectorAll('[data-test="pantry-item"]');
    expect(rows.length).toBe(2);
    expect(rows[0].textContent).toContain('Leche');
    expect(rows[0].textContent).toContain('l');
    expect(rows[1].textContent).toContain('Arroz');
    expect(rows[1].textContent).toContain('::Pantry:NoExpirationDate');
    expect(rows[1].textContent).toContain('::Pantry:NoQuantity');
  });

  it('marca los ítems con advertencia o no verificables (RF-12)', () => {
    pantryItemService.getList.and.returnValue(
      of({
        items: [
          {
            ...milk,
            preferenceWarning: {
              status: PreferenceEvaluationStatus.Match,
              matchedAllergens: ['en:milk'],
              matchedIngredients: ['azúcar'],
            },
          },
          { ...rice, preferenceWarning: { status: PreferenceEvaluationStatus.NotVerifiable, missingIngredients: true } },
        ],
        totalCount: 2,
      }),
    );
    setup();

    const match = query('pantry-warning-match')!;
    expect(match.textContent).toContain('::Warning:Review');
    expect(match.textContent).toContain('::Allergen:milk');
    expect(match.textContent).toContain('azúcar');
    expect(query('pantry-warning-not-verifiable')?.textContent).toContain('::Warning:NotVerifiableBadge');
  });

  it('no marca nada si el servidor no envía advertencias (sin coincidencias o alertas apagadas)', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk, rice], totalCount: 2 }));
    setup();

    expect(query('pantry-warning-match')).toBeNull();
    expect(query('pantry-warning-not-verifiable')).toBeNull();
  });

  it('distingue los consumidos y los pide al activar el filtro', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    setup();

    pantryItemService.getList.and.returnValue(
      of({ items: [{ ...milk, status: PantryItemStatus.Consumed }], totalCount: 1 }),
    );
    component.toggleConsumed(true);
    fixture.detectChanges();

    expect(pantryItemService.getList.calls.mostRecent().args[0].includeConsumed).toBeTrue();
    expect(query('pantry-consumed-badge')?.textContent).toContain('::Pantry:Status:Consumed');
  });

  it('no llama al servidor si la edición tiene cantidad negativa', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    setup();

    component.edit(milk);
    component.form.controls.quantity.setValue(-1);
    component.save();

    expect(component.form.controls.quantity.hasError('min')).toBeTrue();
    expect(pantryItemService.update).not.toHaveBeenCalled();
  });

  it('no llama al servidor si la fecha no es válida', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    setup();

    component.edit(milk);
    component.form.controls.expirationDate.setValue({ year: 2026, month: 2, day: 31 });
    component.save();

    expect(component.form.controls.expirationDate.hasError('ngbDate')).toBeTrue();
    expect(pantryItemService.update).not.toHaveBeenCalled();
  });

  it('precarga el formulario y guarda los datos válidos con el proxy', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    pantryItemService.update.and.returnValue(of({ ...milk, quantity: 1.5 }));
    setup();

    component.edit(milk);
    expect(component.form.getRawValue()).toEqual({
      quantity: 2,
      unit: 'l',
      expirationDate: { year: 2026, month: 11, day: 10 },
    });

    component.form.patchValue({ quantity: 1.5, unit: '  l  ', expirationDate: { year: 2026, month: 11, day: 5 } });
    component.save();

    expect(pantryItemService.update).toHaveBeenCalledWith('item-1', {
      quantity: 1.5,
      unit: 'l',
      expirationDate: '2026-11-05',
    });
    expect(component.isModalOpen()).toBeFalse();
    expect(component.isSaving()).toBeFalse();
    expect(pantryItemService.getList).toHaveBeenCalledTimes(2); // la lista se actualiza
  });

  it('mantiene el modal abierto con lo ingresado si el servidor rechaza los datos', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    pantryItemService.update.and.returnValue(throwError(() => new Error('400')));
    setup();

    component.edit(milk);
    component.form.patchValue({ quantity: 3 });
    component.save();

    expect(component.isModalOpen()).toBeTrue();
    expect(component.isSaving()).toBeFalse();
    expect(component.form.controls.quantity.value).toBe(3);
  });

  it('pide confirmación antes de eliminar y no llama al servidor si se cancela', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    confirmation.warn.and.returnValue(of(Confirmation.Status.reject));
    setup();

    component.delete(milk);

    expect(confirmation.warn).toHaveBeenCalledWith('::Pantry:DeleteConfirmation', '::Pantry:AreYouSure', {
      messageLocalizationParams: ['Leche'],
    });
    expect(pantryItemService.delete).not.toHaveBeenCalled();
  });

  it('elimina el ítem al confirmar y actualiza la lista', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    pantryItemService.delete.and.returnValue(of(undefined));
    confirmation.warn.and.returnValue(of(Confirmation.Status.confirm));
    setup();

    component.delete(milk);

    expect(pantryItemService.delete).toHaveBeenCalledWith('item-1');
    expect(pantryItemService.getList).toHaveBeenCalledTimes(2);
  });

  it('marca un ítem como consumido con el proxy', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    pantryItemService.consume.and.returnValue(of({ ...milk, status: PantryItemStatus.Consumed }));
    setup();

    component.consume(milk);

    expect(pantryItemService.consume).toHaveBeenCalledWith('item-1');
    expect(toaster.success).toHaveBeenCalledWith('::Pantry:ItemConsumed');
  });

  // RF-13: vencidos y próximos a vencer. El estado lo calcula el servidor con la regla del worker.
  const expiredYogurt: PantryItemDto = {
    ...milk,
    id: 'item-3',
    productName: 'Yogur',
    expirationStatus: ExpirationStatus.Expired,
    daysUntilExpiration: -2,
  };

  const expiringCream: PantryItemDto = {
    ...milk,
    id: 'item-4',
    productName: 'Crema',
    expirationStatus: ExpirationStatus.ExpiringSoon,
    daysUntilExpiration: 0,
  };

  it('marca los ítems vencidos y los próximos a vencer, y no los demás (RF-13)', () => {
    pantryItemService.getList.and.returnValue(
      of({
        items: [expiredYogurt, expiringCream, { ...rice, expirationStatus: ExpirationStatus.NoExpirationDate }],
        totalCount: 3,
      }),
    );
    setup();

    const rows = fixture.nativeElement.querySelectorAll('[data-test="pantry-item"]');
    expect(rows[0].querySelector('[data-test="pantry-expired"]')?.textContent).toContain(
      '::Pantry:Expiration:ExpiredDaysAgo',
    );
    expect(rows[0].classList).toContain('pantry-item--expired');
    expect(rows[1].querySelector('[data-test="pantry-expiring"]')?.textContent).toContain(
      '::Pantry:Expiration:ExpiresToday',
    );
    expect(rows[1].classList).toContain('pantry-item--expiring');
    expect(rows[2].querySelector('[data-test="pantry-expired"], [data-test="pantry-expiring"]')).toBeNull();
  });

  it('elige el texto de vencimiento según los días que informa el servidor', () => {
    pantryItemService.getList.and.returnValue(of({ items: [], totalCount: 0 }));
    setup();

    const expiring = (days: number) =>
      component.expirationBadge({ ...milk, expirationStatus: ExpirationStatus.ExpiringSoon, daysUntilExpiration: days });
    const expired = (days: number) =>
      component.expirationBadge({ ...milk, expirationStatus: ExpirationStatus.Expired, daysUntilExpiration: days });

    expect(expiring(0)?.key).toBe('::Pantry:Expiration:ExpiresToday');
    expect(expiring(1)?.key).toBe('::Pantry:Expiration:ExpiresTomorrow');
    expect(expiring(3)).toEqual(
      jasmine.objectContaining({ key: '::Pantry:Expiration:ExpiresInDays', param: '3', css: 'text-bg-warning' }),
    );
    expect(expired(-1)?.key).toBe('::Pantry:Expiration:ExpiredYesterday');
    expect(expired(-5)).toEqual(
      jasmine.objectContaining({ key: '::Pantry:Expiration:ExpiredDaysAgo', param: '5', css: 'text-bg-danger' }),
    );
    // Sin fecha, consumido o fuera del umbral: no hay etiqueta.
    expect(component.expirationBadge({ ...rice, expirationStatus: ExpirationStatus.NoExpirationDate })).toBeUndefined();
    expect(
      component.expirationBadge({ ...milk, expirationStatus: ExpirationStatus.Ok, daysUntilExpiration: 10 }),
    ).toBeUndefined();
    expect(
      component.expirationBadge({ ...milk, expirationStatus: ExpirationStatus.NotApplicable, daysUntilExpiration: null }),
    ).toBeUndefined();
  });

  it('muestra el resumen de vencidos y por vencer', () => {
    pantryItemService.getList.and.returnValue(of({ items: [expiredYogurt, expiringCream], totalCount: 2 }));
    pantryItemService.getExpirationSummary.and.returnValue(
      of({ ...emptySummary, expiredCount: 1, expiringSoonCount: 1 }),
    );
    setup();

    expect(pantryItemService.getExpirationSummary).toHaveBeenCalledWith({ skipHandleError: true });
    expect(query('pantry-summary-expired')?.textContent).toContain('::Pantry:Summary:Expired');
    expect(query('pantry-summary-expiring')?.textContent).toContain('::Pantry:Summary:ExpiringSoon');
    expect(query('pantry-summary-all-good')).toBeNull();
  });

  it('indica que nada vence pronto cuando el resumen no tiene vencidos ni por vencer', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk, rice], totalCount: 2 }));
    setup();

    expect(query('pantry-summary-all-good')?.textContent).toContain('::Pantry:Summary:NothingExpiring');
    expect(query('pantry-summary-expired')).toBeNull();
  });

  it('oculta el resumen si falla, sin afectar la lista', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    pantryItemService.getExpirationSummary.and.returnValue(throwError(() => new Error('500')));
    setup();

    expect(query('pantry-summary')).toBeNull();
    expect(component.state()).toBe('loaded');
    expect(query('pantry-items')).not.toBeNull();
  });

  it('pide sólo los vencidos o por vencer al activar el filtro y comunica si no hay', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    setup();

    pantryItemService.getList.and.returnValue(of({ items: [], totalCount: 0 }));
    const toggle = query('pantry-only-expiring') as HTMLInputElement;
    toggle.checked = true;
    toggle.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    expect(pantryItemService.getList.calls.mostRecent().args[0].onlyExpiring).toBeTrue();
    expect(component.list.page).toBe(0);
    expect(query('pantry-empty-expiring')?.textContent).toContain('::Pantry:EmptyExpiring');
    expect(query('pantry-empty')).toBeNull();
    // Con el filtro activo, "Mostrar consumidos" no aplica.
    expect((fixture.nativeElement.querySelector('#pantry-include-consumed') as HTMLInputElement).disabled).toBeTrue();
  });

  it('actualiza el resumen cada vez que se recarga la lista', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    pantryItemService.consume.and.returnValue(of({ ...milk, status: PantryItemStatus.Consumed }));
    setup();

    component.consume(milk);

    expect(pantryItemService.getExpirationSummary).toHaveBeenCalledTimes(2);
  });

  // RF-14: notas privadas. La nota es del producto para el usuario actual.
  const milkWithNote: PantryItemDto = { ...milk, productId: 'product-1', note: 'comprar descremada' };

  it('muestra la nota del producto como texto, sin interpretar HTML (RF-14)', () => {
    pantryItemService.getList.and.returnValue(
      of({ items: [{ ...milkWithNote, note: '<b>no volver a comprar</b>' }, rice], totalCount: 2 }),
    );
    setup();

    const rows = fixture.nativeElement.querySelectorAll('[data-test="pantry-item"]');
    const note = rows[0].querySelector('[data-test="pantry-note"]') as HTMLElement;
    expect(note.textContent).toContain('<b>no volver a comprar</b>');
    expect(note.querySelector('b')).toBeNull();
    expect(rows[0].querySelector('[data-test="pantry-note-button"]')?.textContent).toContain('::Note:Edit');
    // Sin nota: no se muestra nada y el botón invita a agregarla.
    expect(rows[1].querySelector('[data-test="pantry-note"]')).toBeNull();
    expect(rows[1].querySelector('[data-test="pantry-note-button"]')?.textContent).toContain('::Note:Add');
  });

  it('abre el modal con la nota precargada y cuenta los caracteres', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milkWithNote], totalCount: 1 }));
    setup();

    component.openNote(milkWithNote);

    expect(component.isNoteModalOpen()).toBeTrue();
    expect(component.noteForm.controls.text.value).toBe('comprar descremada');
    expect(component.noteLength()).toBe('comprar descremada'.length);
  });

  it('no llama al servidor si la nota supera el largo máximo', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milkWithNote], totalCount: 1 }));
    setup();

    component.openNote(milkWithNote);
    component.noteForm.controls.text.setValue('a'.repeat(1001));
    component.saveNote();

    expect(component.noteForm.controls.text.hasError('maxlength')).toBeTrue();
    expect(productNoteService.update).not.toHaveBeenCalled();
  });

  it('guarda la nota recortada con el proxy y actualiza la lista', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milk], totalCount: 1 }));
    productNoteService.update.and.returnValue(of({ productId: 'product-1', text: 'sin TACC' }));
    setup();

    component.openNote({ ...milk, productId: 'product-1' });
    component.noteForm.controls.text.setValue('  sin TACC  ');
    component.saveNote();

    expect(productNoteService.update).toHaveBeenCalledWith('product-1', { text: 'sin TACC' });
    expect(component.isNoteModalOpen()).toBeFalse();
    expect(component.isSavingNote()).toBeFalse();
    expect(toaster.success).toHaveBeenCalledWith('::Note:Saved');
    expect(pantryItemService.getList).toHaveBeenCalledTimes(2);
  });

  it('guardar la nota vacía la borra', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milkWithNote], totalCount: 1 }));
    productNoteService.update.and.returnValue(of({ productId: 'product-1', text: null }));
    setup();

    component.openNote(milkWithNote);
    component.noteForm.controls.text.setValue('   ');
    component.saveNote();

    expect(productNoteService.update).toHaveBeenCalledWith('product-1', { text: null });
    expect(toaster.success).toHaveBeenCalledWith('::Note:Deleted');
  });

  it('mantiene el modal abierto con lo escrito si el servidor rechaza la nota', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milkWithNote], totalCount: 1 }));
    productNoteService.update.and.returnValue(throwError(() => new Error('400')));
    setup();

    component.openNote(milkWithNote);
    component.noteForm.controls.text.setValue('nota nueva');
    component.saveNote();

    expect(component.isNoteModalOpen()).toBeTrue();
    expect(component.isSavingNote()).toBeFalse();
    expect(component.noteForm.controls.text.value).toBe('nota nueva');
  });

  it('pide confirmación antes de borrar la nota y no llama al servidor si se cancela', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milkWithNote], totalCount: 1 }));
    confirmation.warn.and.returnValue(of(Confirmation.Status.reject));
    setup();

    component.openNote(milkWithNote);
    component.deleteNote();

    expect(confirmation.warn).toHaveBeenCalledWith('::Note:DeleteConfirmation', '::Pantry:AreYouSure', {
      messageLocalizationParams: ['Leche'],
    });
    expect(productNoteService.delete).not.toHaveBeenCalled();
    expect(component.isNoteModalOpen()).toBeTrue();
  });

  it('borra la nota al confirmar y actualiza la lista', () => {
    pantryItemService.getList.and.returnValue(of({ items: [milkWithNote], totalCount: 1 }));
    productNoteService.delete.and.returnValue(of(undefined));
    confirmation.warn.and.returnValue(of(Confirmation.Status.confirm));
    setup();

    component.openNote(milkWithNote);
    component.deleteNote();

    expect(productNoteService.delete).toHaveBeenCalledWith('product-1');
    expect(component.isNoteModalOpen()).toBeFalse();
    expect(toaster.success).toHaveBeenCalledWith('::Note:Deleted');
    expect(pantryItemService.getList).toHaveBeenCalledTimes(2);
  });
});
