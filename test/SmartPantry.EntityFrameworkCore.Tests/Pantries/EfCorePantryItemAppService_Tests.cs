using SmartPantry.EntityFrameworkCore;

namespace SmartPantry.Pantries;

/// <summary>Pruebas de integración: las de <see cref="PantryItemAppService_Tests{TStartupModule}"/> contra EF Core y SQLite.</summary>
public class EfCorePantryItemAppService_Tests : PantryItemAppService_Tests<SmartPantryEntityFrameworkCoreTestModule>
{
}
