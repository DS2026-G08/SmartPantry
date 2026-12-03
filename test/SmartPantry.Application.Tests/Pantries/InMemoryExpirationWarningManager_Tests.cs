using SmartPantry.InMemory;

namespace SmartPantry.Pantries;

/// <summary>Pruebas unitarias: las de <see cref="ExpirationWarningManager_Tests{TStartupModule}"/> con repositorios en memoria, sin base de datos.</summary>
public class InMemoryExpirationWarningManager_Tests : ExpirationWarningManager_Tests<SmartPantryApplicationUnitTestModule>
{
}
