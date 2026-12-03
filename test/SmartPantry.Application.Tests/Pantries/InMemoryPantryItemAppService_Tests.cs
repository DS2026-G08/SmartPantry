using SmartPantry.InMemory;

namespace SmartPantry.Pantries;

/// <summary>Pruebas unitarias: las de <see cref="PantryItemAppService_Tests{TStartupModule}"/> con repositorios en memoria, sin base de datos.</summary>
public class InMemoryPantryItemAppService_Tests : PantryItemAppService_Tests<SmartPantryApplicationUnitTestModule>
{
}
