using System.ComponentModel.DataAnnotations;

namespace SmartPantry.ProductNotes;

// Validación en servidor. La UI repite el largo máximo por usabilidad, pero no la reemplaza.
public class UpdateProductNoteDto
{
    // Vacío o sólo espacios equivale a borrar la nota.
    [StringLength(ProductNoteConsts.MaxTextLength)]
    public string? Text { get; set; }
}
