using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.Products;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Threading;
using Xunit;
using Volo.Abp.Modularity;

namespace SmartPantry.Pantries;

public abstract class ExpirationWarningManager_Tests<TStartupModule> : SmartPantryApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    // Fecha controlada: las pruebas no dependen del reloj ni del temporizador del worker.
    protected static readonly DateOnly Today = new(2026, 10, 21);

    private readonly ExpirationWarningManager _manager;
    private readonly IRepository<Pantry, Guid> _pantryRepository;
    private readonly IRepository<Product, Guid> _productRepository;
    protected readonly IRepository<PantryItemWarning, Guid> _warningRepository;

    protected ExpirationWarningManager_Tests()
    {
        _manager = GetRequiredService<ExpirationWarningManager>();
        _pantryRepository = GetRequiredService<IRepository<Pantry, Guid>>();
        _productRepository = GetRequiredService<IRepository<Product, Guid>>();
        _warningRepository = GetRequiredService<IRepository<PantryItemWarning, Guid>>();
    }

    [Fact]
    public async Task Should_Warn_Only_Items_Inside_Threshold_On_Limit_Day_Or_Expired()
    {
        var inside = await CreateItemAsync(Today.AddDays(1));
        var limitDay = await CreateItemAsync(Today.AddDays(ExpirationWarningConsts.ThresholdDays));
        var outside = await CreateItemAsync(Today.AddDays(ExpirationWarningConsts.ThresholdDays + 1));
        var expired = await CreateItemAsync(Today.AddDays(-2));
        var withoutDate = await CreateItemAsync(null);
        var consumed = await CreateItemAsync(Today.AddDays(1), consumed: true);

        var result = await ProcessAsync();

        result.ShouldBe(new ExpirationWarningProcessResult(Created: 3, Updated: 0, Reactivated: 0, Deactivated: 0));
        (await GetWarningAsync(inside)).ShouldNotBeNull().IsActive.ShouldBeTrue();
        (await GetWarningAsync(limitDay)).ShouldNotBeNull().IsActive.ShouldBeTrue();
        (await GetWarningAsync(expired)).ShouldNotBeNull().ExpirationDate.ShouldBe(Today.AddDays(-2));
        (await GetWarningAsync(outside)).ShouldBeNull();
        (await GetWarningAsync(withoutDate)).ShouldBeNull();
        (await GetWarningAsync(consumed)).ShouldBeNull();
    }

    [Fact]
    public async Task Should_Keep_A_Single_Warning_Per_Item_When_Processed_Twice()
    {
        var first = await CreateItemAsync(Today.AddDays(1));
        var second = await CreateItemAsync(Today.AddDays(-1));

        await ProcessAsync();
        var secondRun = await ProcessAsync();

        secondRun.HasChanges.ShouldBeFalse();
        var warnings = await WithUnitOfWorkAsync(() => _warningRepository.GetListAsync());
        warnings.Count.ShouldBe(2);
        warnings.Count(w => w.PantryItemId == first).ShouldBe(1);
        warnings.Count(w => w.PantryItemId == second).ShouldBe(1);
    }

    [Fact]
    public async Task Should_Update_Deactivate_And_Reactivate_The_Same_Warning()
    {
        var itemId = await CreateItemAsync(Today.AddDays(2));
        await ProcessAsync();
        var original = (await GetWarningAsync(itemId)).ShouldNotBeNull();

        // Cambia la fecha dentro del umbral: se actualiza la misma advertencia.
        await ChangeExpirationDateAsync(itemId, Today.AddDays(1));
        (await ProcessAsync()).Updated.ShouldBe(1);
        var updated = (await GetWarningAsync(itemId)).ShouldNotBeNull();
        updated.Id.ShouldBe(original.Id);
        updated.ExpirationDate.ShouldBe(Today.AddDays(1));
        updated.IsActive.ShouldBeTrue();

        // Sale del umbral: se desactiva, no se borra.
        await ChangeExpirationDateAsync(itemId, Today.AddDays(10));
        (await ProcessAsync()).Deactivated.ShouldBe(1);
        var deactivated = (await GetWarningAsync(itemId)).ShouldNotBeNull();
        deactivated.Id.ShouldBe(original.Id);
        deactivated.IsActive.ShouldBeFalse();

        // Vuelve a entrar: se reactiva la misma fila.
        await ChangeExpirationDateAsync(itemId, Today.AddDays(ExpirationWarningConsts.ThresholdDays));
        (await ProcessAsync()).Reactivated.ShouldBe(1);
        var reactivated = (await GetWarningAsync(itemId)).ShouldNotBeNull();
        reactivated.Id.ShouldBe(original.Id);
        reactivated.IsActive.ShouldBeTrue();
        reactivated.ExpirationDate.ShouldBe(Today.AddDays(ExpirationWarningConsts.ThresholdDays));
    }

    [Fact]
    public async Task Should_Deactivate_Warning_When_Item_Is_Consumed_Or_Loses_Its_Date()
    {
        var consumedItem = await CreateItemAsync(Today.AddDays(1));
        var itemWithoutDate = await CreateItemAsync(Today.AddDays(1));
        await ProcessAsync();

        await WithUnitOfWorkAsync(async () =>
        {
            var pantry = await GetPantryOfItemAsync(consumedItem);
            pantry.ConsumeItem(consumedItem);
            await _pantryRepository.UpdateAsync(pantry);
        });
        await ChangeExpirationDateAsync(itemWithoutDate, null);

        (await ProcessAsync()).Deactivated.ShouldBe(2);
        (await GetWarningAsync(consumedItem)).ShouldNotBeNull().IsActive.ShouldBeFalse();
        (await GetWarningAsync(itemWithoutDate)).ShouldNotBeNull().IsActive.ShouldBeFalse();
    }

    protected Task<ExpirationWarningProcessResult> ProcessAsync()
    {
        return WithUnitOfWorkAsync(() => _manager.ProcessAsync(Today));
    }

    // Cada ítem queda en una despensa de un propietario distinto: el proceso no depende del usuario actual.
    protected Task<Guid> CreateItemAsync(DateOnly? expirationDate, bool consumed = false)
    {
        return WithUnitOfWorkAsync(async () =>
        {
            // Sin código de barras: el código es único (regla de negocio 4) y cada llamada crea otro producto.
            var product = await _productRepository.InsertAsync(
                new Product(Guid.NewGuid(), "Leche", "La Serenisima"));

            var pantry = new Pantry(Guid.NewGuid(), Guid.NewGuid(), "Despensa de prueba");
            var item = pantry.AddItem(Guid.NewGuid(), product.Id, expirationDate);
            if (consumed)
            {
                pantry.ConsumeItem(item.Id);
            }

            await _pantryRepository.InsertAsync(pantry);
            return item.Id;
        });
    }

    private Task ChangeExpirationDateAsync(Guid itemId, DateOnly? expirationDate)
    {
        return WithUnitOfWorkAsync(async () =>
        {
            var pantry = await GetPantryOfItemAsync(itemId);
            pantry.ChangeItemExpirationDate(itemId, expirationDate);
            await _pantryRepository.UpdateAsync(pantry);
        });
    }

    private Task<Pantry> GetPantryOfItemAsync(Guid itemId)
    {
        return _pantryRepository.GetAsync(p => p.Items.Any(i => i.Id == itemId));
    }

    // RF-15 y Guía de Continuidad: ejecutar dos veces el worker real, con el "hoy" de Argentina.
    [Fact]
    public async Task Should_Not_Duplicate_Warnings_When_The_Worker_Runs_Twice()
    {
        var today = ArgentinaCalendar.GetToday(DateTime.UtcNow);
        var expiringItem = await CreateItemAsync(today.AddDays(1));
        var laterItem = await CreateItemAsync(today.AddDays(ExpirationWarningConsts.ThresholdDays + 5));
        var worker = new RunnableExpirationWarningWorker(
            GetRequiredService<AbpAsyncTimer>(),
            GetRequiredService<IServiceScopeFactory>())
        {
            LazyServiceProvider = GetRequiredService<IAbpLazyServiceProvider>(),
            ServiceProvider = ServiceProvider
        };

        await worker.RunOnceAsync(ServiceProvider);
        await worker.RunOnceAsync(ServiceProvider);

        var warnings = await WithUnitOfWorkAsync(() => _warningRepository.GetListAsync());
        warnings.Count.ShouldBe(1);
        warnings[0].PantryItemId.ShouldBe(expiringItem);
        warnings[0].IsActive.ShouldBeTrue();
        (await GetWarningAsync(laterItem)).ShouldBeNull();
    }

    // Expone una ejecución del worker sin esperar su temporizador. Se crea a mano: no entra en el contenedor.
    [DisableConventionalRegistration]
    private sealed class RunnableExpirationWarningWorker : ExpirationWarningWorker
    {
        public RunnableExpirationWarningWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
            : base(timer, serviceScopeFactory)
        {
        }

        public Task RunOnceAsync(IServiceProvider serviceProvider)
        {
            return DoWorkAsync(new PeriodicBackgroundWorkerContext(serviceProvider));
        }
    }

    private Task<PantryItemWarning?> GetWarningAsync(Guid itemId)
    {
        return WithUnitOfWorkAsync(() => _warningRepository.FindAsync(w =>
            w.PantryItemId == itemId && w.Type == PantryItemWarningType.Expiration));
    }
}
