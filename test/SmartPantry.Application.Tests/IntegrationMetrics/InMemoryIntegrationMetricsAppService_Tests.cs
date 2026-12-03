using SmartPantry.InMemory;

namespace SmartPantry.IntegrationMetrics;

/// <summary>Pruebas unitarias: las de <see cref="IntegrationMetricsAppService_Tests{TStartupModule}"/> con repositorios en memoria, sin base de datos.</summary>
public class InMemoryIntegrationMetricsAppService_Tests : IntegrationMetricsAppService_Tests<SmartPantryApplicationUnitTestModule>
{
}
