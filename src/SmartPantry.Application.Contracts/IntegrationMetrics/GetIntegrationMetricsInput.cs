using System.ComponentModel.DataAnnotations;

namespace SmartPantry.IntegrationMetrics;

public class GetIntegrationMetricsInput
{
    [EnumDataType(typeof(IntegrationMetricsPeriod))]
    public IntegrationMetricsPeriod Period { get; set; } = IntegrationMetricsPeriod.Last7Days;
}
