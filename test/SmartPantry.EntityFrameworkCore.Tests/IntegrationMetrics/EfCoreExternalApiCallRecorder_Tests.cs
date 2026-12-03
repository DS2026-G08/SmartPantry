using SmartPantry.EntityFrameworkCore;

namespace SmartPantry.IntegrationMetrics;

/// <summary>Pruebas de integración: las de <see cref="ExternalApiCallRecorder_Tests{TStartupModule}"/> contra EF Core y SQLite.</summary>
public class EfCoreExternalApiCallRecorder_Tests : ExternalApiCallRecorder_Tests<SmartPantryEntityFrameworkCoreTestModule>
{
}
