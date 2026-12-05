using SmartPantry.InMemory;

namespace SmartPantry.ProductNotes;

/// <summary>Pruebas unitarias: las de <see cref="ProductNoteAppService_Tests{TStartupModule}"/> con repositorios en memoria, sin base de datos.</summary>
public class InMemoryProductNoteAppService_Tests : ProductNoteAppService_Tests<SmartPantryApplicationUnitTestModule>
{
}
