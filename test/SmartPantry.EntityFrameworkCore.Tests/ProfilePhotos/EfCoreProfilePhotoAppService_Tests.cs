using SmartPantry.EntityFrameworkCore;

namespace SmartPantry.ProfilePhotos;

/// <summary>Pruebas de integración: las de <see cref="ProfilePhotoAppService_Tests{TStartupModule}"/> contra EF Core y SQLite.</summary>
public class EfCoreProfilePhotoAppService_Tests : ProfilePhotoAppService_Tests<SmartPantryEntityFrameworkCoreTestModule>
{
}
