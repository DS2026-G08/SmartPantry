using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.ProductNotes;

/// <summary>
/// RF-14: nota privada del usuario autenticado sobre un producto de su despensa.
/// El producto tiene que estar o haber estado en una despensa propia (ítem activo o consumido);
/// si no, todas las operaciones responden 404, igual que un ítem ajeno.
/// </summary>
public interface IProductNoteAppService : IApplicationService
{
    /// <summary>Nota propia del producto; Text = null si todavía no hay nota.</summary>
    Task<ProductNoteDto> GetAsync(Guid productId);

    /// <summary>Crea o reemplaza la nota propia (nunca duplica). Un texto vacío la borra.</summary>
    Task<ProductNoteDto> UpdateAsync(Guid productId, UpdateProductNoteDto input);

    /// <summary>Borra la nota propia. Si no había nota, no hace nada.</summary>
    Task DeleteAsync(Guid productId);
}
