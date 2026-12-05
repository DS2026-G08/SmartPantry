using System;
using Shouldly;
using Xunit;

namespace SmartPantry.Pantries;

public class ExpirationRuleTests
{
    // Fecha controlada: la regla no depende del reloj.
    private static readonly DateOnly Today = new(2026, 10, 21);

    [Theory]
    [InlineData(1)]   // dentro del umbral
    [InlineData(0)]   // vence hoy
    [InlineData(3)]   // día límite (incluido)
    [InlineData(-2)]  // vencido
    public void Item_Activo_Dentro_Del_Umbral_O_Vencido_Requiere_Advertencia(int daysUntilExpiration)
    {
        ExpirationRule
            .RequiresWarning(PantryItemStatus.Active, Today.AddDays(daysUntilExpiration), Today)
            .ShouldBeTrue();
    }

    [Theory]
    [InlineData(4)]   // primer día fuera del umbral
    [InlineData(30)]
    public void Item_Fuera_Del_Umbral_No_Requiere_Advertencia(int daysUntilExpiration)
    {
        ExpirationRule
            .RequiresWarning(PantryItemStatus.Active, Today.AddDays(daysUntilExpiration), Today)
            .ShouldBeFalse();
    }

    [Fact]
    public void Item_Sin_Fecha_No_Requiere_Advertencia()
    {
        ExpirationRule.RequiresWarning(PantryItemStatus.Active, null, Today).ShouldBeFalse();
    }

    [Fact]
    public void Item_Consumido_No_Requiere_Advertencia()
    {
        ExpirationRule.RequiresWarning(PantryItemStatus.Consumed, Today.AddDays(1), Today).ShouldBeFalse();
    }

    [Fact]
    public void Limite_Es_Hoy_Mas_El_Umbral()
    {
        ExpirationRule.GetWarningLimit(Today).ShouldBe(new DateOnly(2026, 10, 24));
    }

    // RF-13: estado de vencimiento que muestra "Mi despensa".
    [Theory]
    [InlineData(-30, ExpirationStatus.Expired)]
    [InlineData(-1, ExpirationStatus.Expired)]        // venció ayer
    [InlineData(0, ExpirationStatus.ExpiringSoon)]    // vence hoy: todavía no venció
    [InlineData(1, ExpirationStatus.ExpiringSoon)]
    [InlineData(3, ExpirationStatus.ExpiringSoon)]    // día límite (incluido)
    [InlineData(4, ExpirationStatus.Ok)]              // primer día fuera del umbral
    [InlineData(30, ExpirationStatus.Ok)]
    public void Estado_De_Un_Item_Activo_Segun_Los_Dias_Que_Faltan(int daysUntilExpiration, ExpirationStatus expected)
    {
        ExpirationRule
            .GetStatus(PantryItemStatus.Active, Today.AddDays(daysUntilExpiration), Today)
            .ShouldBe(expected);
    }

    [Fact]
    public void Estado_De_Un_Item_Activo_Sin_Fecha()
    {
        ExpirationRule.GetStatus(PantryItemStatus.Active, null, Today).ShouldBe(ExpirationStatus.NoExpirationDate);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    [InlineData(null)]
    public void Un_Item_Consumido_No_Tiene_Estado_De_Vencimiento(int? daysUntilExpiration)
    {
        DateOnly? expirationDate = daysUntilExpiration.HasValue ? Today.AddDays(daysUntilExpiration.Value) : null;

        ExpirationRule.GetStatus(PantryItemStatus.Consumed, expirationDate, Today).ShouldBe(ExpirationStatus.NotApplicable);
        ExpirationRule.GetDaysUntilExpiration(PantryItemStatus.Consumed, expirationDate, Today).ShouldBeNull();
    }

    // La pantalla y el worker no pueden contradecirse: "por vencer" o "vencido" es exactamente
    // el caso en el que el worker crea la advertencia.
    [Fact]
    public void El_Estado_Coincide_Con_La_Advertencia_Del_Worker()
    {
        var statuses = new[] { PantryItemStatus.Active, PantryItemStatus.Consumed };

        foreach (var status in statuses)
        {
            for (var days = -10; days <= 10; days++)
            {
                AssertMatchesWorker(status, Today.AddDays(days));
            }

            AssertMatchesWorker(status, null);
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 3)]
    [InlineData(-2, -2)]
    public void Dias_Hasta_El_Vencimiento(int daysUntilExpiration, int expected)
    {
        ExpirationRule
            .GetDaysUntilExpiration(PantryItemStatus.Active, Today.AddDays(daysUntilExpiration), Today)
            .ShouldBe(expected);
    }

    [Fact]
    public void Sin_Fecha_No_Hay_Dias_Hasta_El_Vencimiento()
    {
        ExpirationRule.GetDaysUntilExpiration(PantryItemStatus.Active, null, Today).ShouldBeNull();
    }

    private static void AssertMatchesWorker(PantryItemStatus status, DateOnly? expirationDate)
    {
        var expirationStatus = ExpirationRule.GetStatus(status, expirationDate, Today);
        var shownAsWarning = expirationStatus is ExpirationStatus.ExpiringSoon or ExpirationStatus.Expired;

        shownAsWarning.ShouldBe(
            ExpirationRule.RequiresWarning(status, expirationDate, Today),
            $"Estado {status} con fecha {expirationDate?.ToString() ?? "(sin fecha)"}");
    }
}
