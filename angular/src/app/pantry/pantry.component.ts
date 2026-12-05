import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { NgbDatepickerModule, NgbDateStruct, NgbPaginationModule } from '@ng-bootstrap/ng-bootstrap';
import { NgxValidateCoreModule } from '@ngx-validate/core';
import { catchError, EMPTY, finalize } from 'rxjs';
import { ListService, LocalizationPipe } from '@abp/ng.core';
import {
  ButtonComponent,
  Confirmation,
  ConfirmationService,
  ModalCloseDirective,
  ModalComponent,
  ToasterService,
} from '@abp/ng.theme.shared';
import {
  ExpirationStatus,
  GetPantryItemListDto,
  PantryExpirationSummaryDto,
  PantryItemDto,
  PantryItemService,
  PantryItemStatus,
} from '../proxy/pantries';
import { PreferenceEvaluationStatus } from '../proxy/preferences';
import { ProductNoteService } from '../proxy/product-notes';
import { AllergenLabel } from '../shared/catalog';
import { preferenceMatches } from '../shared/preference-warning';
import { toDateStruct, toIsoDate, validDateValidator } from '../shared/calendar-date';

// Mismo máximo que PantryItemConsts.MaxUnitLength en el BackEnd.
export const MAX_UNIT_LENGTH = 16;

// Mismo máximo que ProductNoteConsts.MaxTextLength en el BackEnd.
export const MAX_NOTE_LENGTH = 1000;

export type PantryLoadState = 'loading' | 'error' | 'loaded';

/** RF-13: etiqueta de vencimiento de un ítem, ya resuelta a clave de localización. */
export interface ExpirationBadge {
  key: string;
  param: string;
  css: 'text-bg-danger' | 'text-bg-warning';
  testId: 'pantry-expired' | 'pantry-expiring';
}

// Editar, consumir y eliminar usan el manejo de errores predeterminado de ABP, que ya muestra
// un mensaje comprensible; acá sólo se evita que el error quede como "no manejado".
const ignoreHandledError = () => undefined;

@Component({
  selector: 'app-pantry',
  templateUrl: './pantry.component.html',
  styleUrl: './pantry.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    // Muestra debajo de cada campo los mensajes de validación localizados de ABP.
    NgxValidateCoreModule,
    NgbDatepickerModule,
    NgbPaginationModule,
    ModalComponent,
    ModalCloseDirective,
    ButtonComponent,
    LocalizationPipe,
    DatePipe,
    DecimalPipe,
    RouterLink,
  ],
  providers: [ListService],
})
export class PantryComponent {
  readonly list = inject<ListService<GetPantryItemListDto>>(ListService);
  private readonly pantryItemService = inject(PantryItemService);
  private readonly productNoteService = inject(ProductNoteService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly toaster = inject(ToasterService);
  private readonly fb = inject(FormBuilder);

  readonly statuses = PantryItemStatus;
  readonly expirationStatuses = ExpirationStatus;
  readonly preferenceStatuses = PreferenceEvaluationStatus;
  readonly maxUnitLength = MAX_UNIT_LENGTH;
  readonly maxNoteLength = MAX_NOTE_LENGTH;

  readonly state = signal<PantryLoadState>('loading');
  readonly items = signal<PantryItemDto[]>([]);
  readonly totalCount = signal(0);
  readonly includeConsumed = signal(false);
  // RF-13: filtro "Sólo vencidos o por vencer" y resumen por estado. El estado de cada ítem lo
  // calcula el servidor con la regla del worker; la UI no repite el umbral ni la fecha de hoy.
  readonly onlyExpiring = signal(false);
  readonly summary = signal<PantryExpirationSummaryDto | undefined>(undefined);

  readonly selectedItem = signal<PantryItemDto | undefined>(undefined);
  readonly isModalOpen = signal(false);
  readonly isSaving = signal(false);

  // RF-14: nota privada sobre el producto del ítem (una por usuario y producto).
  readonly noteItem = signal<PantryItemDto | undefined>(undefined);
  readonly isNoteModalOpen = signal(false);
  readonly isSavingNote = signal(false);
  readonly noteForm = this.fb.group({
    text: this.fb.nonNullable.control('', Validators.maxLength(MAX_NOTE_LENGTH)),
  });

  // La interfaz repite las reglas del servidor por usabilidad; el servidor sigue validando.
  readonly form = this.fb.group({
    quantity: this.fb.control<number | null>(null, Validators.min(0)),
    unit: this.fb.control<string | null>(null, Validators.maxLength(MAX_UNIT_LENGTH)),
    expirationDate: this.fb.control<NgbDateStruct | null>(null, validDateValidator),
  });

  constructor() {
    this.list
      .hookToQuery(query => {
        this.state.set('loading');
        // skipHandleError: el componente muestra su propio estado de error con "Reintentar"
        // en lugar del modal global de ABP sobre una pantalla vacía.
        return this.pantryItemService
          .getList(
            {
              skipCount: query.skipCount,
              maxResultCount: query.maxResultCount,
              includeConsumed: this.includeConsumed(),
              onlyExpiring: this.onlyExpiring(),
            },
            { skipHandleError: true },
          )
          .pipe(
            catchError(() => {
              this.state.set('error');
              return EMPTY;
            }),
          );
      })
      .pipe(takeUntilDestroyed())
      .subscribe(result => {
        this.items.set(result.items ?? []);
        this.totalCount.set(result.totalCount ?? 0);
        this.state.set('loaded');
        // Cada vez que cambia la lista (guardar, consumir, eliminar) el resumen se actualiza.
        this.loadSummary();
      });
  }

  // El resumen es complementario: si falla, se oculta y la lista sigue funcionando.
  loadSummary() {
    this.pantryItemService.getExpirationSummary({ skipHandleError: true }).subscribe({
      next: summary => this.summary.set(summary),
      error: () => this.summary.set(undefined),
    });
  }

  expirationBadge(item: PantryItemDto): ExpirationBadge | undefined {
    const days = item.daysUntilExpiration;
    if (days == null) {
      return undefined;
    }

    if (item.expirationStatus === ExpirationStatus.Expired) {
      return {
        key: days === -1 ? '::Pantry:Expiration:ExpiredYesterday' : '::Pantry:Expiration:ExpiredDaysAgo',
        param: String(-days),
        css: 'text-bg-danger',
        testId: 'pantry-expired',
      };
    }

    if (item.expirationStatus === ExpirationStatus.ExpiringSoon) {
      const key =
        days === 0
          ? '::Pantry:Expiration:ExpiresToday'
          : days === 1
            ? '::Pantry:Expiration:ExpiresTomorrow'
            : '::Pantry:Expiration:ExpiresInDays';
      return { key, param: String(days), css: 'text-bg-warning', testId: 'pantry-expiring' };
    }

    return undefined;
  }

  // RF-12: el servidor sólo envía la advertencia si el usuario tiene encendido "Mostrar alertas".
  warningMatches(item: PantryItemDto): AllergenLabel[] {
    return preferenceMatches(item.preferenceWarning);
  }

  retry() {
    this.list.get();
  }

  toggleConsumed(includeConsumed: boolean) {
    this.includeConsumed.set(includeConsumed);
    this.list.page = 0;
    this.list.get();
  }

  toggleOnlyExpiring(onlyExpiring: boolean) {
    this.onlyExpiring.set(onlyExpiring);
    this.list.page = 0;
    this.list.get();
  }

  changePage(page: number) {
    this.list.page = page - 1; // ngb-pagination empieza en 1, ListService en 0
  }

  edit(item: PantryItemDto) {
    this.selectedItem.set(item);
    this.form.reset({
      quantity: item.quantity ?? null,
      unit: item.unit ?? null,
      expirationDate: toDateStruct(item.expirationDate),
    });
    this.isModalOpen.set(true);
  }

  save() {
    const item = this.selectedItem();
    if (!item || this.isSaving()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { quantity, unit, expirationDate } = this.form.getRawValue();
    this.isSaving.set(true);

    // Si el servidor rechaza los datos, ABP muestra su mensaje y el modal sigue abierto
    // con lo ingresado: sólo se cierra cuando la actualización termina bien.
    this.pantryItemService
      .update(item.id!, {
        quantity: quantity ?? null,
        unit: unit?.trim() || null,
        expirationDate: toIsoDate(expirationDate),
      })
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: () => {
          this.isModalOpen.set(false);
          this.toaster.success('::Pantry:ItemSaved');
          this.list.get();
        },
        error: ignoreHandledError,
      });
  }

  consume(item: PantryItemDto) {
    this.pantryItemService.consume(item.id!).subscribe({
      next: () => {
        this.toaster.success('::Pantry:ItemConsumed');
        this.list.get();
      },
      error: ignoreHandledError,
    });
  }

  delete(item: PantryItemDto) {
    this.confirmation
      .warn('::Pantry:DeleteConfirmation', '::Pantry:AreYouSure', {
        messageLocalizationParams: [item.productName ?? ''],
      })
      .subscribe(status => {
        if (status !== Confirmation.Status.confirm) {
          return; // cancelado: no se llama al servidor
        }

        this.pantryItemService.delete(item.id!).subscribe({
          next: () => {
            this.toaster.success('::Pantry:ItemDeleted');
            this.list.get();
          },
          error: ignoreHandledError,
        });
      });
  }

  openNote(item: PantryItemDto) {
    this.noteItem.set(item);
    this.noteForm.reset({ text: item.note ?? '' });
    this.isNoteModalOpen.set(true);
  }

  noteLength(): number {
    return this.noteForm.controls.text.value.length;
  }

  // Guardar un texto vacío equivale a borrar la nota: el servidor no guarda notas vacías.
  saveNote() {
    const item = this.noteItem();
    if (!item || this.isSavingNote()) {
      return;
    }

    if (this.noteForm.invalid) {
      this.noteForm.markAllAsTouched();
      return;
    }

    const text = this.noteForm.controls.text.value.trim();
    this.isSavingNote.set(true);

    // Si el servidor rechaza la nota, ABP muestra su mensaje y el modal sigue abierto con lo escrito.
    this.productNoteService
      .update(item.productId!, { text: text || null })
      .pipe(finalize(() => this.isSavingNote.set(false)))
      .subscribe({
        next: () => {
          this.isNoteModalOpen.set(false);
          this.toaster.success(text ? '::Note:Saved' : '::Note:Deleted');
          this.list.get();
        },
        error: ignoreHandledError,
      });
  }

  deleteNote() {
    const item = this.noteItem();
    if (!item) {
      return;
    }

    this.confirmation
      .warn('::Note:DeleteConfirmation', '::Pantry:AreYouSure', {
        messageLocalizationParams: [item.productName ?? ''],
      })
      .subscribe(status => {
        if (status !== Confirmation.Status.confirm) {
          return; // cancelado: no se llama al servidor
        }

        this.isSavingNote.set(true);
        this.productNoteService
          .delete(item.productId!)
          .pipe(finalize(() => this.isSavingNote.set(false)))
          .subscribe({
            next: () => {
              this.isNoteModalOpen.set(false);
              this.toaster.success('::Note:Deleted');
              this.list.get();
            },
            error: ignoreHandledError,
          });
      });
  }
}
