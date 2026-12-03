using SmartPantry.EntityFrameworkCore;

namespace SmartPantry.IntegrationMetrics;

/// <summary>Pruebas de integración: las de <see cref="IntegrationMetricsAppService_Tests{TStartupModule}"/> contra EF Core y SQLite.</summary>
public class EfCoreIntegrationMetricsAppService_Tests : IntegrationMetricsAppService_Tests<SmartPantryEntityFrameworkCoreTestModule>
{
}
