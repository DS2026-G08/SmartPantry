using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace SmartPantry.ProductNotes;

/// <summary>
/// RF-14 / HU-06: nota privada de un usuario sobre un producto de su despensa.
/// Se asocia a la pareja usuario + producto, no al ítem: una nota como "no volver a comprar"
/// sigue existiendo aunque el ítem se consuma o se elimine, y dos ítems del mismo producto
/// comparten la nota. Hay una sola por usuario y producto (índice único en OwnerId, ProductId).
/// </summary>
public class ProductNote : AuditedAggregateRoot<Guid>
{
    // Propietario persistido: el AppService lo toma siempre de ICurrentUser, nunca de la petición.
    public Guid OwnerId { get; private set; }

    public Guid ProductId { get; private set; }

    public string Text { get; private set; } = null!;

    // Constructor privado para Entity Framework Core
    private ProductNote()
    {
    }

    public ProductNote(Guid id, Guid ownerId, Guid productId, string text)
        : base(id)
    {
        if (ownerId == Guid.Empty)
        {
            throw new ArgumentException("La nota debe pertenecer a un usuario.", nameof(ownerId));
        }

        if (productId == Guid.Empty)
        {
            throw new ArgumentException("La nota debe referenciar un producto.", nameof(productId));
        }

        OwnerId = ownerId;
        ProductId = productId;
        SetText(text);
    }

    public void SetText(string text)
    {
        var normalized = NormalizeText(text)
            ?? throw new ArgumentException("Una nota no puede quedar vacía: para quitarla hay que eliminarla.", nameof(text));

        Check.Length(normalized, nameof(text), ProductNoteConsts.MaxTextLength);
        Text = normalized;
    }

    /// <summary>
    /// Recorta los espacios de los extremos. Devuelve null si no queda texto: guardar una nota
    /// vacía equivale a borrarla, así nunca hay notas vacías guardadas.
    /// </summary>
    public static string? NormalizeText(string? text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
