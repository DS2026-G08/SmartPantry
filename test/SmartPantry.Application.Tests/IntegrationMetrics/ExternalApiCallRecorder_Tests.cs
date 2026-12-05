using System;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Xunit;
using Volo.Abp.Modularity;

namespace SmartPantry.IntegrationMetrics;

// Parte 5 (HU-05): registro de las llamadas a Open Food Facts.
public abstract class ExternalApiCallRecorder_Tests<TStartupModule> : SmartPantryApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly IExternalApiCallRecorder _recorder;
    private readonly IRepository<ExternalApiCall, Guid> _callRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    protected ExternalApiCallRecorder_Tests()
    {
        _recorder = GetRequiredService<IExternalApiCallRecorder>();
        _callRepository = GetRequiredService<IRepository<ExternalApiCall, Guid>>();
        _unitOfWorkManager = GetRequiredService<IUnitOfWorkManager>();
    }

    [Fact]
    public async Task Should_Save_Type_Result_Status_And_Duration()
    {
        await _recorder.RecordAsync(ExternalApiCallType.Barcode, ExternalApiCallResult.NotFound, 404, 85);

        var call = await WithUnitOfWorkAsync(() => _callRepository.SingleAsync());
        call.Type.ShouldBe(ExternalApiCallType.Barcode);
        call.Result.ShouldBe(ExternalApiCallResult.NotFound);
        call.HttpStatusCode.ShouldBe(404);
        call.DurationMs.ShouldBe(85);
        call.CreationTime.ShouldNotBe(default);
    }

    // Simula una búsqueda que termina en error: el AppService lanza una excepción y la unidad de
    // trabajo del request nunca se completa. La llamada igual tiene que quedar registrada.
    [Fact]
    public async Task Should_Keep_The_Call_When_The_Outer_Unit_Of_Work_Is_Not_Completed()
    {
        using (_unitOfWorkManager.Begin(requiresNew: true))
        {
            await _recorder.RecordAsync(ExternalApiCallType.TextSearch, ExternalApiCallResult.Timeout, null, 15000);
            // Sin CompleteAsync: se descarta lo que hizo esta unidad de trabajo.
        }

        var call = await WithUnitOfWorkAsync(() => _callRepository.SingleAsync());
        call.Result.ShouldBe(ExternalApiCallResult.Timeout);
        call.HttpStatusCode.ShouldBeNull();
    }
}
