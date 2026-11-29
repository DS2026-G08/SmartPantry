using System;
using System.Collections.Generic;

namespace SmartPantry.IntegrationMetrics;

/// <summary>
/// HU-05: métricas de las llamadas a Open Food Facts en un período. "Error" es todo resultado
/// distinto de Success y NotFound (no encontrado es una respuesta válida del proveedor).
/// </summary>
public class IntegrationMetricsDto
{
    public IntegrationMetricsPeriod Period { get; set; }

    /// <summary>Inicio del período (incluido).</summary>
    public DateTime From { get; set; }

    /// <summary>Momento de la consulta: fin del período.</summary>
    public DateTime To { get; set; }

    public int TotalCalls { get; set; }

    public int ErrorCalls { get; set; }

    /// <summary>Porcentaje de llamadas con error, de 0 a 100 con un decimal; 0 si no hubo llamadas.</summary>
    public double ErrorRate { get; set; }

    /// <summary>Llamadas rechazadas con HTTP 429: la señal de uso excesivo.</summary>
    public int RateLimitedCalls { get; set; }

    /// <summary>Null si no hubo llamadas.</summary>
    public int? AverageDurationMs { get; set; }

    /// <summary>Null si no hubo llamadas.</summary>
    public int? MaxDurationMs { get; set; }

    public List<IntegrationMetricsByTypeDto> ByType { get; set; } = new();

    public List<IntegrationMetricsByResultDto> ByResult { get; set; } = new();

    /// <summary>Un elemento por día del período, del más viejo al más nuevo, incluidos los días sin llamadas.</summary>
    public List<IntegrationMetricsByDayDto> ByDay { get; set; } = new();

    /// <summary>Los últimos errores del período, del más nuevo al más viejo.</summary>
    public List<ExternalApiCallDto> RecentErrors { get; set; } = new();
}

public class IntegrationMetricsByTypeDto
{
    public ExternalApiCallType Type { get; set; }

    public int Calls { get; set; }

    public int Errors { get; set; }

    public int AverageDurationMs { get; set; }
}

public class IntegrationMetricsByResultDto
{
    public ExternalApiCallResult Result { get; set; }

    public int Calls { get; set; }
}

public class IntegrationMetricsByDayDto
{
    public DateOnly Date { get; set; }

    public int Calls { get; set; }

    public int Errors { get; set; }
}

public class ExternalApiCallDto
{
    public DateTime CreationTime { get; set; }

    public ExternalApiCallType Type { get; set; }

    public ExternalApiCallResult Result { get; set; }

    public int? HttpStatusCode { get; set; }

    public int DurationMs { get; set; }
}
