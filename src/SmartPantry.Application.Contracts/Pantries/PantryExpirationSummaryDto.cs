namespace SmartPantry.Pantries;

/// <summary>
/// RF-13: cantidad de ítems activos de la despensa propia en cada estado de vencimiento.
/// Los consumidos no se cuentan: son historial.
/// </summary>
public class PantryExpirationSummaryDto
{
    public int ExpiredCount { get; set; }

    public int ExpiringSoonCount { get; set; }

    public int OkCount { get; set; }

    public int NoExpirationDateCount { get; set; }

    /// <summary>Umbral vigente en días, para que la UI lo muestre sin repetir la constante.</summary>
    public int ThresholdDays { get; set; }
}
