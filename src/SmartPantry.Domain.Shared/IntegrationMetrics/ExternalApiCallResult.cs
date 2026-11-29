namespace SmartPantry.IntegrationMetrics;

/// <summary>
/// Resultado de una llamada a Open Food Facts. <see cref="Success"/> y <see cref="NotFound"/> son
/// respuestas válidas del proveedor; el resto son errores (ver ExternalApiCall.IsError).
/// </summary>
public enum ExternalApiCallResult
{
    Success = 0,

    /// <summary>El proveedor respondió 404: el código no existe. No es un error de la integración.</summary>
    NotFound = 1,

    /// <summary>HTTP 429: se superó el límite de solicitudes del proveedor.</summary>
    RateLimited = 2,

    /// <summary>Otro código HTTP no exitoso (por ejemplo 500 o 503).</summary>
    HttpError = 3,

    /// <summary>Se agotó el tiempo de espera del HttpClient.</summary>
    Timeout = 4,

    /// <summary>No se pudo conectar (DNS, red, TLS).</summary>
    ConnectionError = 5,

    /// <summary>La respuesta llegó pero el JSON no pudo interpretarse.</summary>
    InvalidResponse = 6
}
