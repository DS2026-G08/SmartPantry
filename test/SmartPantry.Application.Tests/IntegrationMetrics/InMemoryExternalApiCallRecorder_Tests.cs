using SmartPantry.InMemory;

namespace SmartPantry.IntegrationMetrics;

/// <summary>Pruebas unitarias: las de <see cref="ExternalApiCallRecorder_Tests{TStartupModule}"/> con repositorios en memoria, sin base de datos.</summary>
public class InMemoryExternalApiCallRecorder_Tests : ExternalApiCallRecorder_Tests<SmartPantryApplicationUnitTestModule>
{
}
