using SmartPantry.EntityFrameworkCore;

namespace SmartPantry.ProductNotes;

/// <summary>Pruebas de integración: las de <see cref="ProductNoteAppService_Tests{TStartupModule}"/> contra EF Core y SQLite.</summary>
public class EfCoreProductNoteAppService_Tests : ProductNoteAppService_Tests<SmartPantryEntityFrameworkCoreTestModule>
{
}
