using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SmartPantry.IntegrationMetrics;

public class ExternalApiCallRecorder : IExternalApiCallRecorder, ITransientDependency
{
    private readonly IRepository<ExternalApiCall, Guid> _repository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;
    private readonly ILogger<ExternalApiCallRecorder> _logger;

    public ExternalApiCallRecorder(
        IRepository<ExternalApiCall, Guid> repository,
        IUnitOfWorkManager unitOfWorkManager,
        IGuidGenerator guidGenerator,
        IClock clock,
        ILogger<ExternalApiCallRecorder> logger)
    {
        _repository = repository;
        _unitOfWorkManager = unitOfWorkManager;
        _guidGenerator = guidGenerator;
        _clock = clock;
        _logger = logger;
    }

    public async Task RecordAsync(ExternalApiCallType type, ExternalApiCallResult result, int? httpStatusCode, long durationMs)
    {
        try
        {
            // Unidad de trabajo propia: cuando Open Food Facts falla, el AppService lanza una
            // BusinessException y ABP descarta la unidad de trabajo del request. Sin esta, justo
            // los errores (lo que más le interesa al admin) no quedarían guardados.
            using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);

            await _repository.InsertAsync(new ExternalApiCall(
                _guidGenerator.Create(),
                type,
                result,
                httpStatusCode,
                (int)Math.Clamp(durationMs, 0, int.MaxValue),
                _clock.Now));

            await uow.CompleteAsync();
        }
        catch (Exception ex)
        {
            // Las métricas no pueden romper la búsqueda del usuario.
            _logger.LogWarning(ex, "No se pudo registrar la llamada a Open Food Facts para las métricas.");
        }
    }
}
