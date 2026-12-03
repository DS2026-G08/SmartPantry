using SmartPantry.InMemory;

namespace SmartPantry.ProfilePhotos;

/// <summary>Pruebas unitarias: las de <see cref="ProfilePhotoAppService_Tests{TStartupModule}"/> con repositorios en memoria, sin base de datos.</summary>
public class InMemoryProfilePhotoAppService_Tests : ProfilePhotoAppService_Tests<SmartPantryApplicationUnitTestModule>
{
}
