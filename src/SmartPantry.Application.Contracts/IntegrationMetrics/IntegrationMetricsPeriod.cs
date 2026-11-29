namespace SmartPantry.IntegrationMetrics;

/// <summary>Período de las métricas. Los de días incluyen el día de hoy completo.</summary>
public enum IntegrationMetricsPeriod
{
    /// <summary>Las últimas 24 horas desde ahora.</summary>
    Last24Hours = 0,

    /// <summary>Hoy y los 6 días anteriores.</summary>
    Last7Days = 1,

    /// <summary>Hoy y los 29 días anteriores.</summary>
    Last30Days = 2
}
