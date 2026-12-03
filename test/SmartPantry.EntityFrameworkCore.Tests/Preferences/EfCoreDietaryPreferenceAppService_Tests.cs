using SmartPantry.EntityFrameworkCore;

namespace SmartPantry.Preferences;

/// <summary>Pruebas de integración: las de <see cref="DietaryPreferenceAppService_Tests{TStartupModule}"/> contra EF Core y SQLite.</summary>
public class EfCoreDietaryPreferenceAppService_Tests : DietaryPreferenceAppService_Tests<SmartPantryEntityFrameworkCoreTestModule>
{
}
