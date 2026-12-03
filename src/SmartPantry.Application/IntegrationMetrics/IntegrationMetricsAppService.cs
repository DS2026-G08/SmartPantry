using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.Permissions;
using Volo.Abp.Domain.Repositories;

namespace SmartPantry.IntegrationMetrics;

/// <summary>
/// HU-05: métricas de las llamadas a Open Food Facts. Sólo el Administrador (tabla de actores):
/// sin el permiso, ABP responde 403.
/// Todo se calcula con agregaciones en la base: a memoria llegan sólo unas pocas filas agrupadas.
/// </summary>
[Authorize(SmartPantryPermissions.IntegrationMetrics.Default)]
public class IntegrationMetricsAppService : SmartPantryAppService, IIntegrationMetricsAppService
{
    public const int MaxRecentErrors = 20;

    private readonly IRepository<ExternalApiCall, Guid> _callRepository;

    public IntegrationMetricsAppService(IRepository<ExternalApiCall, Guid> callRepository)
    {
        _callRepository = callRepository;
    }

    public async Task<IntegrationMetricsDto> GetAsync(GetIntegrationMetricsInput input)
    {
        var to = Clock.Now;
        var from = GetPeriodStart(input.Period, to);

        var queryable = await _callRepository.GetQueryableAsync();
        var calls = queryable.Where(x => x.CreationTime >= from && x.CreationTime <= to);

        // Misma regla que ExternalApiCall.IsError, escrita acá para que EF la traduzca a SQL.
        var byType = await AsyncExecuter.ToListAsync(
            calls.GroupBy(x => x.Type).Select(g => new
            {
                Type = g.Key,
                Calls = g.Count(),
                Errors = g.Sum(x => x.Result != ExternalApiCallResult.Success && x.Result != ExternalApiCallResult.NotFound ? 1 : 0),
                TotalDurationMs = g.Sum(x => (long)x.DurationMs),
                MaxDurationMs = g.Max(x => x.DurationMs)
            }));

        var byResult = await AsyncExecuter.ToListAsync(
            calls.GroupBy(x => x.Result).Select(g => new IntegrationMetricsByResultDto
            {
                Result = g.Key,
                Calls = g.Count()
            }));

        var byDay = await AsyncExecuter.ToListAsync(
            calls.GroupBy(x => x.CreationTime.Date).Select(g => new
            {
                Date = g.Key,
                Calls = g.Count(),
                Errors = g.Sum(x => x.Result != ExternalApiCallResult.Success && x.Result != ExternalApiCallResult.NotFound ? 1 : 0)
            }));

        var recentErrors = await AsyncExecuter.ToListAsync(
            calls
                .Where(x => x.Result != ExternalApiCallResult.Success && x.Result != ExternalApiCallResult.NotFound)
                .OrderByDescending(x => x.CreationTime)
                .Take(MaxRecentErrors)
                .Select(x => new ExternalApiCallDto
                {
                    CreationTime = x.CreationTime,
                    Type = x.Type,
                    Result = x.Result,
                    HttpStatusCode = x.HttpStatusCode,
                    DurationMs = x.DurationMs
                }));

        var totalCalls = byType.Sum(x => x.Calls);
        var errorCalls = byType.Sum(x => x.Errors);
        var totalDurationMs = byType.Sum(x => x.TotalDurationMs);

        return new IntegrationMetricsDto
        {
            Period = input.Period,
            From = from,
            To = to,
            TotalCalls = totalCalls,
            ErrorCalls = errorCalls,
            ErrorRate = totalCalls == 0 ? 0 : Math.Round(errorCalls * 100.0 / totalCalls, 1),
            RateLimitedCalls = byResult.Where(x => x.Result == ExternalApiCallResult.RateLimited).Sum(x => x.Calls),
            AverageDurationMs = totalCalls == 0 ? null : Average(totalDurationMs, totalCalls),
            MaxDurationMs = totalCalls == 0 ? null : byType.Max(x => x.MaxDurationMs),
            ByType = byType
                .OrderBy(x => x.Type)
                .Select(x => new IntegrationMetricsByTypeDto
                {
                    Type = x.Type,
                    Calls = x.Calls,
                    Errors = x.Errors,
                    AverageDurationMs = Average(x.TotalDurationMs, x.Calls)
                })
                .ToList(),
            ByResult = byResult.OrderBy(x => x.Result).ToList(),
            ByDay = FillDays(from, to, byDay.ToDictionary(x => DateOnly.FromDateTime(x.Date), x => (x.Calls, x.Errors))),
            RecentErrors = recentErrors
        };
    }

    /// <summary>Las 24 horas son móviles; los períodos en días empiezan a las 0 h para que cada barra sea un día completo.</summary>
    public static DateTime GetPeriodStart(IntegrationMetricsPeriod period, DateTime now)
    {
        return period switch
        {
            IntegrationMetricsPeriod.Last24Hours => now.AddHours(-24),
            IntegrationMetricsPeriod.Last30Days => now.Date.AddDays(-29),
            _ => now.Date.AddDays(-6)
        };
    }

    // Incluye los días sin llamadas: un día en cero también es información (por ejemplo, el servicio caído).
    private static List<IntegrationMetricsByDayDto> FillDays(
        DateTime from,
        DateTime to,
        IReadOnlyDictionary<DateOnly, (int Calls, int Errors)> counts)
    {
        var days = new List<IntegrationMetricsByDayDto>();
        for (var day = DateOnly.FromDateTime(from); day <= DateOnly.FromDateTime(to); day = day.AddDays(1))
        {
            counts.TryGetValue(day, out var count);
            days.Add(new IntegrationMetricsByDayDto { Date = day, Calls = count.Calls, Errors = count.Errors });
        }

        return days;
    }

    private static int Average(long totalDurationMs, int calls)
    {
        return (int)Math.Round((double)totalDurationMs / calls);
    }
}
