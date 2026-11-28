using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.Preferences;
using SmartPantry.ProductNotes;
using SmartPantry.Products;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.Pantries;

/// <summary>
/// RF-10, RF-11 y RF-13: ítems de la despensa del usuario autenticado.
/// El propietario se obtiene siempre de ICurrentUser, nunca de la petición. Un ítem de otro
/// usuario se trata igual que uno inexistente (404), así la API no revela que existe.
/// </summary>
[Authorize]
public class PantryItemAppService : SmartPantryAppService, IPantryItemAppService
{
    private readonly IRepository<Pantry, Guid> _pantryRepository;
    private readonly IRepository<Product, Guid> _productRepository;
    private readonly IRepository<DietaryPreference, Guid> _preferenceRepository;
    private readonly IRepository<PreferenceWarning, Guid> _preferenceWarningRepository;
    private readonly PreferenceWarningManager _preferenceWarningManager;
    private readonly IRepository<ProductNote, Guid> _noteRepository;

    public PantryItemAppService(
        IRepository<Pantry, Guid> pantryRepository,
        IRepository<Product, Guid> productRepository,
        IRepository<DietaryPreference, Guid> preferenceRepository,
        IRepository<PreferenceWarning, Guid> preferenceWarningRepository,
        PreferenceWarningManager preferenceWarningManager,
        IRepository<ProductNote, Guid> noteRepository)
    {
        _pantryRepository = pantryRepository;
        _productRepository = productRepository;
        _preferenceRepository = preferenceRepository;
        _preferenceWarningRepository = preferenceWarningRepository;
        _preferenceWarningManager = preferenceWarningManager;
        _noteRepository = noteRepository;
    }

    public async Task<PagedResultDto<PantryItemDto>> GetListAsync(GetPantryItemListDto input)
    {
        var ownerId = CurrentUser.GetId();
        var today = GetToday();
        var pantries = await _pantryRepository.GetQueryableAsync();
        var products = await _productRepository.GetQueryableAsync();

        var ownItems =
            from pantry in pantries
            where pantry.OwnerId == ownerId
            from item in pantry.Items
            select item;

        if (input.OnlyExpiring)
        {
            // RF-13: el mismo criterio que ExpirationRule.RequiresWarning, expresado como consulta
            // para que el filtro y la paginación se resuelvan en la base.
            var warningLimit = ExpirationRule.GetWarningLimit(today);
            ownItems = ownItems.Where(item =>
                item.Status == PantryItemStatus.Active
                && item.ExpirationDate != null
                && item.ExpirationDate <= warningLimit);
        }
        else if (!input.IncludeConsumed)
        {
            ownItems = ownItems.Where(item => item.Status == PantryItemStatus.Active);
        }

        var query =
            from item in ownItems
            join product in products on item.ProductId equals product.Id
            select new { item, product };

        var totalCount = await AsyncExecuter.CountAsync(query);

        // Primero los activos; dentro de cada estado, los que vencen antes y al final los sin fecha.
        var page = await AsyncExecuter.ToListAsync(query
            .OrderBy(x => x.item.Status)
            .ThenBy(x => x.item.ExpirationDate == null)
            .ThenBy(x => x.item.ExpirationDate)
            .ThenBy(x => x.product.Name)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        var items = page.Select(x => MapToDto(x.item, x.product, today)).ToList();
        await AttachPreferenceWarningsAsync(items);
        await AttachNotesAsync(items);

        return new PagedResultDto<PantryItemDto>(totalCount, items);
    }

    public async Task<PantryItemDto> GetAsync(Guid id)
    {
        var pantry = await GetOwnPantryOfItemAsync(id);
        return await MapToDtoAsync(pantry.GetItem(id));
    }

    public async Task<PantryItemDto> CreateAsync(CreatePantryItemDto input)
    {
        var ownerId = CurrentUser.GetId();
        var product = await _productRepository.GetAsync(input.ProductId);

        // El ítem va a la primera despensa del usuario; si todavía no tiene, se crea.
        var ownPantries = (await _pantryRepository.WithDetailsAsync())
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name);
        var pantry = await AsyncExecuter.FirstOrDefaultAsync(ownPantries);
        var isNewPantry = pantry is null;
        pantry ??= new Pantry(GuidGenerator.Create(), ownerId, PantryConsts.DefaultName);

        var item = pantry.AddItem(GuidGenerator.Create(), product.Id, input.ExpirationDate, input.Quantity, input.Unit);

        if (isNewPantry)
        {
            await _pantryRepository.InsertAsync(pantry, autoSave: true);
        }
        else
        {
            await _pantryRepository.UpdateAsync(pantry, autoSave: true);
        }

        // RF-12 "al agregar": el ítem ya existe en la base, así que su advertencia se puede guardar.
        var preference = await _preferenceRepository.FindAsync(p => p.UserId == ownerId);
        var warning = await _preferenceWarningManager.RefreshForItemAsync(item.Id, product, preference);

        var dto = MapToDto(item, product, GetToday());
        if (warning != null && preference is { ShowAlerts: true })
        {
            dto.PreferenceWarning = PreferenceMapping.ToDto(warning);
        }

        // Si el producto ya estuvo en la despensa, su nota sigue vigente (RF-14).
        await AttachNotesAsync(new List<PantryItemDto> { dto });

        return dto;
    }

    public async Task<PantryItemDto> UpdateAsync(Guid id, UpdatePantryItemDto input)
    {
        var pantry = await GetOwnPantryOfItemAsync(id);
        pantry.UpdateItem(id, input.ExpirationDate, input.Quantity, input.Unit);
        await _pantryRepository.UpdateAsync(pantry, autoSave: true);

        return await MapToDtoAsync(pantry.GetItem(id));
    }

    public async Task<PantryItemDto> ConsumeAsync(Guid id)
    {
        var pantry = await GetOwnPantryOfItemAsync(id);
        pantry.ConsumeItem(id);
        await _pantryRepository.UpdateAsync(pantry, autoSave: true);

        // Un ítem consumido ya no necesita advertencia; queda sólo como historial.
        await _preferenceWarningManager.DeactivateForItemAsync(id);

        return await MapToDtoAsync(pantry.GetItem(id));
    }

    public async Task DeleteAsync(Guid id)
    {
        var pantry = await GetOwnPantryOfItemAsync(id);
        pantry.RemoveItem(id);
        await _pantryRepository.UpdateAsync(pantry, autoSave: true);
    }

    public async Task<PantryExpirationSummaryDto> GetExpirationSummaryAsync()
    {
        var ownerId = CurrentUser.GetId();
        var today = GetToday();
        var pantries = await _pantryRepository.GetQueryableAsync();

        // Sólo se traen las fechas de los ítems activos propios; el estado se calcula con la
        // regla del dominio para no repetirla en la consulta.
        var expirationDates = await AsyncExecuter.ToListAsync(
            from pantry in pantries
            where pantry.OwnerId == ownerId
            from item in pantry.Items
            where item.Status == PantryItemStatus.Active
            select item.ExpirationDate);

        var countByStatus = expirationDates
            .GroupBy(date => ExpirationRule.GetStatus(PantryItemStatus.Active, date, today))
            .ToDictionary(group => group.Key, group => group.Count());

        return new PantryExpirationSummaryDto
        {
            ExpiredCount = countByStatus.GetValueOrDefault(ExpirationStatus.Expired),
            ExpiringSoonCount = countByStatus.GetValueOrDefault(ExpirationStatus.ExpiringSoon),
            OkCount = countByStatus.GetValueOrDefault(ExpirationStatus.Ok),
            NoExpirationDateCount = countByStatus.GetValueOrDefault(ExpirationStatus.NoExpirationDate),
            ThresholdDays = ExpirationWarningConsts.ThresholdDays
        };
    }

    // "Hoy" es el día calendario de Argentina, igual que en el worker del TP08 (ArgentinaCalendar).
    private static DateOnly GetToday()
    {
        return ArgentinaCalendar.GetToday(DateTime.UtcNow);
    }

    // Busca la despensa del usuario actual que contiene el ítem. Si el ítem no existe o es
    // de otro usuario, el resultado es el mismo: EntityNotFoundException, que ABP traduce a 404.
    private async Task<Pantry> GetOwnPantryOfItemAsync(Guid itemId)
    {
        var ownerId = CurrentUser.GetId();
        var pantry = await _pantryRepository.FindAsync(p =>
            p.OwnerId == ownerId && p.Items.Any(i => i.Id == itemId));

        return pantry ?? throw new EntityNotFoundException(typeof(PantryItem), itemId);
    }

    private async Task<PantryItemDto> MapToDtoAsync(PantryItem item)
    {
        var product = await _productRepository.GetAsync(item.ProductId);
        var dto = MapToDto(item, product, GetToday());
        var items = new List<PantryItemDto> { dto };
        await AttachPreferenceWarningsAsync(items);
        await AttachNotesAsync(items);
        return dto;
    }

    // RF-12 en el listado: sólo las advertencias activas, y sólo si el usuario quiere ver alertas.
    private async Task AttachPreferenceWarningsAsync(List<PantryItemDto> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        var ownerId = CurrentUser.GetId();
        var preference = await _preferenceRepository.FindAsync(p => p.UserId == ownerId);
        if (preference is not { ShowAlerts: true })
        {
            return; // sin preferencias no hay advertencias; con alertas apagadas no se muestran
        }

        var itemIds = items.Select(i => i.Id).ToList();
        var warnings = await _preferenceWarningRepository.GetListAsync(w =>
            w.IsActive && itemIds.Contains(w.PantryItemId));
        var warningsByItem = warnings.ToDictionary(w => w.PantryItemId);

        foreach (var item in items)
        {
            if (warningsByItem.TryGetValue(item.Id, out var warning))
            {
                item.PreferenceWarning = PreferenceMapping.ToDto(warning);
            }
        }
    }

    // RF-14: la nota es del producto para el usuario actual, así que dos ítems del mismo
    // producto muestran la misma nota. Sólo se leen las notas propias (regla 3).
    private async Task AttachNotesAsync(List<PantryItemDto> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        var ownerId = CurrentUser.GetId();
        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        var notes = await _noteRepository.GetListAsync(n =>
            n.OwnerId == ownerId && productIds.Contains(n.ProductId));
        var textByProduct = notes.ToDictionary(n => n.ProductId, n => n.Text);

        foreach (var item in items)
        {
            item.Note = textByProduct.GetValueOrDefault(item.ProductId);
        }
    }

    private static PantryItemDto MapToDto(PantryItem item, Product product, DateOnly today)
    {
        return new PantryItemDto
        {
            Id = item.Id,
            ProductId = item.ProductId,
            ProductName = product.Name,
            ProductBrand = product.Brand,
            Status = item.Status,
            ExpirationDate = item.ExpirationDate,
            Quantity = item.Quantity,
            Unit = item.Unit,
            ExpirationStatus = ExpirationRule.GetStatus(item.Status, item.ExpirationDate, today),
            DaysUntilExpiration = ExpirationRule.GetDaysUntilExpiration(item.Status, item.ExpirationDate, today)
        };
    }
}
