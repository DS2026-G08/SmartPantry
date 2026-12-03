namespace SmartPantry.Pantries;

/// <summary>
/// Estado de vencimiento de un ítem de la despensa (RF-13). Se calcula con la misma regla
/// del worker del TP08 (<c>ExpirationRule</c>): ExpiringSoon y Expired son exactamente los
/// casos en los que el worker genera una advertencia de vencimiento.
/// </summary>
public enum ExpirationStatus
{
    /// <summary>El ítem activo no tiene fecha de vencimiento: no hay nada que avisar.</summary>
    NoExpirationDate = 1,

    /// <summary>Vence después del umbral.</summary>
    Ok = 2,

    /// <summary>Vence hoy o dentro del umbral (el día límite se incluye).</summary>
    ExpiringSoon = 3,

    /// <summary>La fecha de vencimiento ya pasó.</summary>
    Expired = 4,

    /// <summary>El ítem ya se consumió: su vencimiento no corresponde.</summary>
    NotApplicable = 5
}
