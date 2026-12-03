using System;
using Shouldly;
using Xunit;

namespace SmartPantry.IntegrationMetrics;

public class ExternalApiCallTests
{
    [Fact]
    public void Guarda_Tipo_Resultado_Codigo_Duracion_Y_Fecha()
    {
        var time = new DateTime(2026, 11, 29, 10, 30, 0);

        var call = new ExternalApiCall(Guid.NewGuid(), ExternalApiCallType.TextSearch, ExternalApiCallResult.RateLimited, 429, 120, time);

        call.Type.ShouldBe(ExternalApiCallType.TextSearch);
        call.Result.ShouldBe(ExternalApiCallResult.RateLimited);
        call.HttpStatusCode.ShouldBe(429);
        call.DurationMs.ShouldBe(120);
        call.CreationTime.ShouldBe(time);
    }

    [Fact]
    public void Rechaza_Una_Duracion_Negativa()
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new ExternalApiCall(Guid.NewGuid(), ExternalApiCallType.Barcode, ExternalApiCallResult.Success, 200, -1, DateTime.Now));
    }

    [Theory]
    [InlineData(ExternalApiCallResult.Success, false)]
    [InlineData(ExternalApiCallResult.NotFound, false)]
    [InlineData(ExternalApiCallResult.RateLimited, true)]
    [InlineData(ExternalApiCallResult.HttpError, true)]
    [InlineData(ExternalApiCallResult.Timeout, true)]
    [InlineData(ExternalApiCallResult.ConnectionError, true)]
    [InlineData(ExternalApiCallResult.InvalidResponse, true)]
    public void No_Encontrado_No_Cuenta_Como_Error(ExternalApiCallResult result, bool isError)
    {
        ExternalApiCall.IsError(result).ShouldBe(isError);
    }
}
