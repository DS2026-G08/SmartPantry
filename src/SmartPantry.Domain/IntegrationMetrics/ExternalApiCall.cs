using System;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;

namespace SmartPantry.IntegrationMetrics;

/// <summary>
/// HU-05: una llamada a Open Food Facts, guardada para las métricas del administrador.
/// Regla 5: sólo se guarda tipo, resultado, código HTTP, duración y fecha. No se guarda el usuario,
/// el código de barras, el texto buscado ni la respuesta del proveedor.
/// BasicAggregateRoot: no necesita ExtraProperties ni ConcurrencyStamp, porque una llamada no se modifica.
/// </summary>
public class ExternalApiCall : BasicAggregateRoot<Guid>, IHasCreationTime
{
    public ExternalApiCallType Type { get; private set; }

    public ExternalApiCallResult Result { get; private set; }

    /// <summary>Código HTTP recibido; null si no hubo respuesta (tiempo agotado o sin conexión).</summary>
    public int? HttpStatusCode { get; private set; }

    public int DurationMs { get; private set; }

    public DateTime CreationTime { get; private set; }

    // Constructor privado para Entity Framework Core
    private ExternalApiCall()
    {
    }

    // La fecha llega desde IClock en vez de dejar que ABP la complete: así las pruebas pueden
    // registrar llamadas de días anteriores.
    public ExternalApiCall(
        Guid id,
        ExternalApiCallType type,
        ExternalApiCallResult result,
        int? httpStatusCode,
        int durationMs,
        DateTime creationTime)
        : base(id)
    {
        if (durationMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationMs), "La duración no puede ser negativa.");
        }

        Type = type;
        Result = result;
        HttpStatusCode = httpStatusCode;
        DurationMs = durationMs;
        CreationTime = creationTime;
    }

    /// <summary>
    /// "No encontrado" es una respuesta válida del proveedor, no un error de la integración.
    /// La consulta de métricas repite esta regla dentro de la expresión que se traduce a SQL.
    /// </summary>
    public static bool IsError(ExternalApiCallResult result)
    {
        return result is not (ExternalApiCallResult.Success or ExternalApiCallResult.NotFound);
    }
}
