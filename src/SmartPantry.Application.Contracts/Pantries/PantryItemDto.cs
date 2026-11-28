using System;
using SmartPantry.Preferences;
using Volo.Abp.Application.Dtos;

namespace SmartPantry.Pantries;

public class PantryItemDto : EntityDto<Guid>
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public string? ProductBrand { get; set; }
    public PantryItemStatus Status { get; set; }

    // Los datos opcionales quedan en null cuando no se informan (RF-09): la UI no inventa valores.
    public DateOnly? ExpirationDate { get; set; }
    public decimal? Quantity { get; set; }
    public string? Unit { get; set; }

    /// <summary>RF-13: estado de vencimiento calculado con la regla del worker (umbral de 3 días).</summary>
    public ExpirationStatus ExpirationStatus { get; set; }

    /// <summary>Días hasta el vencimiento (0 = hoy, negativo = vencido). Null si no tiene fecha o está consumido.</summary>
    public int? DaysUntilExpiration { get; set; }

    /// <summary>
    /// RF-12: advertencia activa del ítem según las preferencias (Match o NotVerifiable). Es null si no
    /// hay advertencia o si el usuario apagó "Mostrar alertas".
    /// </summary>
    public PreferenceEvaluationDto? PreferenceWarning { get; set; }

    /// <summary>RF-14: nota privada del usuario actual sobre el producto; null si no escribió una.</summary>
    public string? Note { get; set; }
}
