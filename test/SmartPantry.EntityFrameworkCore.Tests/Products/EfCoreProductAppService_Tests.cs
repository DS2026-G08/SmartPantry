using SmartPantry.EntityFrameworkCore;

namespace SmartPantry.Products;

/// <summary>Pruebas de integración: las de <see cref="ProductAppService_Tests{TStartupModule}"/> contra EF Core y SQLite.</summary>
public class EfCoreProductAppService_Tests : ProductAppService_Tests<SmartPantryEntityFrameworkCoreTestModule>
{
}
