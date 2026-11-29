using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.IntegrationMetrics;

/// <summary>
/// HU-05: el administrador consulta métricas de la integración con Open Food Facts para detectar
/// errores y uso excesivo. Requiere el permiso SmartPantry.IntegrationMetrics (403 sin él).
/// </summary>
public interface IIntegrationMetricsAppService : IApplicationService
{
    /// <summary>GET /api/app/integration-metrics?period=...</summary>
    Task<IntegrationMetricsDto> GetAsync(GetIntegrationMetricsInput input);
}
