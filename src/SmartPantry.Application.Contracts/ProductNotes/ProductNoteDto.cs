using System;

namespace SmartPantry.ProductNotes;

/// <summary>
/// Nota del usuario actual sobre un producto. Si todavía no escribió una, Text es null
/// (no se responde 404: el 404 queda reservado para un producto que no está en su despensa).
/// </summary>
public class ProductNoteDto
{
    public Guid ProductId { get; set; }

    public string? Text { get; set; }

    /// <summary>Última vez que se guardó la nota; null si no hay nota.</summary>
    public DateTime? LastModificationTime { get; set; }
}
