using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using SmartPantry.Permissions;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using Xunit;
using Volo.Abp.Modularity;

namespace SmartPantry.IntegrationMetrics;

// Parte 5 (HU-05): métricas de la integración con Open Food Facts.
// Las pruebas usan AlwaysAllowAuthorizationService, así que no pueden comprobar el 403 de un usuario
// estándar: se verifica qué permiso exige el servicio, y el 403 se prueba a mano.
public abstract class IntegrationMetricsAppService_Tests<TStartupModule> : SmartPantryApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly IIntegrationMetricsAppService _metricsAppService;
    private readonly IRepository<ExternalApiCall, Guid> _callRepository;
    private readonly IClock _clock;

    protected IntegrationMetricsAppService_Tests()
    {
        _metricsAppService = GetRequiredService<IIntegrationMetricsAppService>();
        _callRepository = GetRequiredService<IRepository<ExternalApiCall, Guid>>();
        _clock = GetRequiredService<IClock>();
    }

    [Fact]
    public void Should_Require_The_Integration_Metrics_Permission()
    {
        var attribute = typeof(IntegrationMetricsAppService).GetCustomAttribute<AuthorizeAttribute>();

        attribute.ShouldNotBeNull();
        attribute.Policy.ShouldBe(SmartPantryPermissions.IntegrationMetrics.Default);
    }

    [Fact]
    public async Task Should_Count_Calls_Errors_And_Rate_Limits_Without_Counting_Not_Found_As_Error()
    {
        var today = _clock.Now.Date;
        await AddCallAsync(ExternalApiCallType.Barcode, ExternalApiCallResult.Success, 100, today);
        await AddCallAsync(ExternalApiCallType.Barcode, ExternalApiCallResult.NotFound, 200, today);
        await AddCallAsync(ExternalApiCallType.TextSearch, ExternalApiCallResult.Success, 300, today);
        await AddCallAsync(ExternalApiCallType.TextSearch, ExternalApiCallResult.RateLimited, 50, today);
        await AddCallAsync(ExternalApiCallType.TextSearch, ExternalApiCallResult.Timeout, 15000, today);

        var metrics = await _metricsAppService.GetAsync(new GetIntegrationMetricsInput());

        metrics.TotalCalls.ShouldBe(5);
        metrics.ErrorCalls.ShouldBe(2);
        metrics.ErrorRate.ShouldBe(40);
        metrics.RateLimitedCalls.ShouldBe(1);
        metrics.AverageDurationMs.ShouldBe(3130);
        metrics.MaxDurationMs.ShouldBe(15000);

        var barcode = metrics.ByType.Single(x => x.Type == ExternalApiCallType.Barcode);
        barcode.Calls.ShouldBe(2);
        barcode.Errors.ShouldBe(0);
        barcode.AverageDurationMs.ShouldBe(150);

        var textSearch = metrics.ByType.Single(x => x.Type == ExternalApiCallType.TextSearch);
        textSearch.Calls.ShouldBe(3);
        textSearch.Errors.ShouldBe(2);

        metrics.ByResult.Single(x => x.Result == ExternalApiCallResult.Success).Calls.ShouldBe(2);
        metrics.ByResult.Single(x => x.Result == ExternalApiCallResult.NotFound).Calls.ShouldBe(1);
    }

    [Fact]
    public async Task Should_Only_Include_Calls_Of_The_Period_And_Fill_Days_Without_Calls()
    {
        var today = _clock.Now.Date;
        await AddCallAsync(ExternalApiCallType.Barcode, ExternalApiCallResult.Success, 100, today);
        await AddCallAsync(ExternalApiCallType.Barcode, ExternalApiCallResult.HttpError, 100, today.AddDays(-2).AddHours(12));
        await AddCallAsync(ExternalApiCallType.Barcode, ExternalApiCallResult.Success, 100, today.AddDays(-2).AddHours(13));
        await AddCallAsync(ExternalApiCallType.Barcode, ExternalApiCallResult.Success, 100, today.AddDays(-6).AddHours(1));
        await AddCallAsync(ExternalApiCallType.Barcode, ExternalApiCallResult.Success, 100, today.AddDays(-7).AddHours(23)); // fuera de 7 días

        var lastWeek = await _metricsAppService.GetAsync(new GetIntegrationMetricsInput { Period = IntegrationMetricsPeriod.Last7Days });
        var lastMonth = await _metricsAppService.GetAsync(new GetIntegrationMetricsInput { Period = IntegrationMetricsPeriod.Last30Days });

        lastWeek.TotalCalls.ShouldBe(4);
        lastWeek.From.ShouldBe(today.AddDays(-6));
        lastWeek.ByDay.Count.ShouldBe(7);
        lastWeek.ByDay.First().Date.ShouldBe(DateOnly.FromDateTime(today.AddDays(-6)));
        lastWeek.ByDay.Last().Date.ShouldBe(DateOnly.FromDateTime(today));

        var twoDaysAgo = lastWeek.ByDay.Single(x => x.Date == DateOnly.FromDateTime(today.AddDays(-2)));
        twoDaysAgo.Calls.ShouldBe(2);
        twoDaysAgo.Errors.ShouldBe(1);
        lastWeek.ByDay.Single(x => x.Date == DateOnly.FromDateTime(today.AddDays(-1))).Calls.ShouldBe(0);
        lastWeek.ByDay.Sum(x => x.Calls).ShouldBe(4);

        lastMonth.TotalCalls.ShouldBe(5);
        lastMonth.ByDay.Count.ShouldBe(30);
    }

    [Fact]
    public async Task Should_List_The_Latest_Errors_Newest_First_Up_To_The_Limit()
    {
        var start = _clock.Now.Date;
        for (var i = 0; i < IntegrationMetricsAppService.MaxRecentErrors + 5; i++)
        {
            await AddCallAsync(ExternalApiCallType.TextSearch, ExternalApiCallResult.HttpError, 10, start.AddSeconds(i), 503);
        }

        await AddCallAsync(ExternalApiCallType.Barcode, ExternalApiCallResult.NotFound, 10, start.AddMinutes(30), 404);

        var metrics = await _metricsAppService.GetAsync(new GetIntegrationMetricsInput());

        metrics.RecentErrors.Count.ShouldBe(IntegrationMetricsAppService.MaxRecentErrors);
        metrics.RecentErrors.ShouldAllBe(x => x.Result == ExternalApiCallResult.HttpError && x.HttpStatusCode == 503);
        metrics.RecentErrors.Select(x => x.CreationTime).ShouldBeInOrder(SortDirection.Descending);
        metrics.RecentErrors.First().CreationTime.ShouldBe(start.AddSeconds(IntegrationMetricsAppService.MaxRecentErrors + 4));
    }

    [Fact]
    public async Task Should_Return_Zeros_When_There_Are_No_Calls()
    {
        var metrics = await _metricsAppService.GetAsync(new GetIntegrationMetricsInput { Period = IntegrationMetricsPeriod.Last24Hours });

        metrics.TotalCalls.ShouldBe(0);
        metrics.ErrorRate.ShouldBe(0);
        metrics.AverageDurationMs.ShouldBeNull();
        metrics.MaxDurationMs.ShouldBeNull();
        metrics.ByType.ShouldBeEmpty();
        metrics.RecentErrors.ShouldBeEmpty();
        metrics.ByDay.ShouldAllBe(x => x.Calls == 0);
    }

    private Task AddCallAsync(
        ExternalApiCallType type,
        ExternalApiCallResult result,
        int durationMs,
        DateTime creationTime,
        int? httpStatusCode = null)
    {
        return WithUnitOfWorkAsync(() => _callRepository.InsertAsync(
            new ExternalApiCall(Guid.NewGuid(), type, result, httpStatusCode, durationMs, creationTime)));
    }
}
