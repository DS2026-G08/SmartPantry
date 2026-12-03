using SmartPantry.InMemory;

namespace SmartPantry.Preferences;

/// <summary>Pruebas unitarias: las de <see cref="DietaryPreferenceAppService_Tests{TStartupModule}"/> con repositorios en memoria, sin base de datos.</summary>
public class InMemoryDietaryPreferenceAppService_Tests : DietaryPreferenceAppService_Tests<SmartPantryApplicationUnitTestModule>
{
}
