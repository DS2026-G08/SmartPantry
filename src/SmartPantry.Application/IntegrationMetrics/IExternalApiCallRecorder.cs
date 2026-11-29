using System.Threading.Tasks;

namespace SmartPantry.IntegrationMetrics;

/// <summary>
/// Guarda cada llamada a Open Food Facts para las métricas de HU-05. Lo usa el cliente del proveedor
/// (HttpApi.Host); no es un AppService, así que ABP no lo publica como API.
/// </summary>
public interface IExternalApiCallRecorder
{
    /// <summary>Nunca lanza una excepción: si no se puede guardar, sólo lo deja en el log.</summary>
    Task RecordAsync(ExternalApiCallType type, ExternalApiCallResult result, int? httpStatusCode, long durationMs);
}
