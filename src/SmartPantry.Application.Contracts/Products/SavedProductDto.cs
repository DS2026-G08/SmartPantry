using SmartPantry.Preferences;

namespace SmartPantry.Products;

/// <summary>
/// Resultado de guardar un producto del catálogo externo (RF-08). Además del producto, trae la
/// comparación con las preferencias del usuario actual (RF-12: "al abrir, guardar o agregar").
/// </summary>
public class SavedProductDto : ProductDto
{
    /// <summary>Null si el usuario apagó "Mostrar alertas".</summary>
    public PreferenceEvaluationDto? Preferences { get; set; }
}
