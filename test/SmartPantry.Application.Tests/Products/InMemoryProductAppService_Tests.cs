using SmartPantry.InMemory;

namespace SmartPantry.Products;

/// <summary>Pruebas unitarias: las de <see cref="ProductAppService_Tests{TStartupModule}"/> con repositorios en memoria, sin base de datos.</summary>
public class InMemoryProductAppService_Tests : ProductAppService_Tests<SmartPantryApplicationUnitTestModule>
{
}
