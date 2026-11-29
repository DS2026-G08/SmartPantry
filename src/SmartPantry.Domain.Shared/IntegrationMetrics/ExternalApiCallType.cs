namespace SmartPantry.IntegrationMetrics;

/// <summary>Tipo de llamada a Open Food Facts (HU-05, RNF de Observabilidad).</summary>
public enum ExternalApiCallType
{
    /// <summary>Consulta de un producto por código de barras (Product Opener API v3).</summary>
    Barcode = 0,

    /// <summary>Búsqueda por texto (Search-a-licious).</summary>
    TextSearch = 1
}
