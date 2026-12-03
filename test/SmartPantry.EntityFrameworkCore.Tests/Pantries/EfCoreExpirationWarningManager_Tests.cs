using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using SmartPantry.EntityFrameworkCore;
using Xunit;

namespace SmartPantry.Pantries;

/// <summary>
/// Pruebas de integración: las de <see cref="ExpirationWarningManager_Tests{TStartupModule}"/> contra EF Core
/// y SQLite, más la que depende del índice único de la base.
/// </summary>
public class EfCoreExpirationWarningManager_Tests : ExpirationWarningManager_Tests<SmartPantryEntityFrameworkCoreTestModule>
{
    [Fact]
    public async Task Should_Reject_A_Second_Warning_For_The_Same_Item_And_Type()
    {
        // Simula una ejecución cercana que no vio la advertencia ya guardada por otra:
        // el índice único de la base impide el duplicado.
        var itemId = await CreateItemAsync(Today.AddDays(1));
        await ProcessAsync();

        await Should.ThrowAsync<DbUpdateException>(async () =>
        {
            await WithUnitOfWorkAsync(() => _warningRepository.InsertAsync(
                new PantryItemWarning(Guid.NewGuid(), itemId, PantryItemWarningType.Expiration, Today.AddDays(1)),
                autoSave: true));
        });

        var warnings = await WithUnitOfWorkAsync(() => _warningRepository.GetListAsync(w => w.PantryItemId == itemId));
        warnings.Count.ShouldBe(1);
    }
}
