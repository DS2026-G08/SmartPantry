using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.Pantries;
using SmartPantry.Products;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.ProductNotes;

/// <summary>
/// RF-14 / HU-06: notas privadas sobre productos de la despensa.
/// Regla de negocio 3: la nota se busca siempre con el usuario de ICurrentUser; ningún endpoint
/// recibe un id de usuario, así nadie puede leer ni modificar la nota de otro.
/// El texto de la nota es un dato privado: no se escribe en ningún log.
/// </summary>
[Authorize]
public class ProductNoteAppService : SmartPantryAppService, IProductNoteAppService
{
    private readonly IRepository<ProductNote, Guid> _noteRepository;
    private readonly IRepository<Pantry, Guid> _pantryRepository;

    public ProductNoteAppService(
        IRepository<ProductNote, Guid> noteRepository,
        IRepository<Pantry, Guid> pantryRepository)
    {
        _noteRepository = noteRepository;
        _pantryRepository = pantryRepository;
    }

    public async Task<ProductNoteDto> GetAsync(Guid productId)
    {
        var ownerId = CurrentUser.GetId();
        await CheckProductIsInOwnPantryAsync(ownerId, productId);

        var note = await FindOwnNoteAsync(ownerId, productId);
        return MapToDto(productId, note);
    }

    public async Task<ProductNoteDto> UpdateAsync(Guid productId, UpdateProductNoteDto input)
    {
        var ownerId = CurrentUser.GetId();
        await CheckProductIsInOwnPantryAsync(ownerId, productId);

        var note = await FindOwnNoteAsync(ownerId, productId);
        var text = ProductNote.NormalizeText(input.Text);

        // Texto vacío = borrar: no se guardan notas vacías.
        if (text is null)
        {
            if (note != null)
            {
                await _noteRepository.DeleteAsync(note, autoSave: true);
            }

            return MapToDto(productId, null);
        }

        // Crea o actualiza la única nota del usuario para el producto. El índice único
        // (OwnerId, ProductId) protege además contra dos guardados simultáneos.
        if (note is null)
        {
            note = new ProductNote(GuidGenerator.Create(), ownerId, productId, text);
            await _noteRepository.InsertAsync(note, autoSave: true);
        }
        else
        {
            note.SetText(text);
            await _noteRepository.UpdateAsync(note, autoSave: true);
        }

        return MapToDto(productId, note);
    }

    public async Task DeleteAsync(Guid productId)
    {
        var ownerId = CurrentUser.GetId();
        await CheckProductIsInOwnPantryAsync(ownerId, productId);

        var note = await FindOwnNoteAsync(ownerId, productId);
        if (note != null)
        {
            await _noteRepository.DeleteAsync(note, autoSave: true);
        }
    }

    // RF-14 "sobre un producto de su despensa": el producto tiene que estar en alguna despensa
    // del usuario actual, como ítem activo o consumido. Si no está (o el producto no existe),
    // EntityNotFoundException, que ABP traduce a 404: el mismo criterio que un ítem ajeno.
    private async Task CheckProductIsInOwnPantryAsync(Guid ownerId, Guid productId)
    {
        var pantries = await _pantryRepository.GetQueryableAsync();
        var isInOwnPantry = await AsyncExecuter.AnyAsync(
            from pantry in pantries
            where pantry.OwnerId == ownerId
            from item in pantry.Items
            where item.ProductId == productId
            select item);

        if (!isInOwnPantry)
        {
            throw new EntityNotFoundException(typeof(Product), productId);
        }
    }

    private Task<ProductNote?> FindOwnNoteAsync(Guid ownerId, Guid productId)
    {
        return _noteRepository.FindAsync(n => n.OwnerId == ownerId && n.ProductId == productId);
    }

    private static ProductNoteDto MapToDto(Guid productId, ProductNote? note)
    {
        return new ProductNoteDto
        {
            ProductId = productId,
            Text = note?.Text,
            LastModificationTime = note is null ? null : note.LastModificationTime ?? note.CreationTime
        };
    }
}
