using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.IntegrationMetrics;
using SmartPantry.Pantries;
using SmartPantry.Preferences;
using SmartPantry.ProductNotes;
using SmartPantry.ProfilePhotos;
using Volo.Abp.Authorization;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SmartPantry.Security;

/// <summary>
/// Accesos rechazados con la autorización real de ABP (Guía de Continuidad: integración mínima).
/// Sin sesión, ABP lanza <see cref="AbpAuthorizationException"/>, que la API traduce a 401;
/// con sesión pero sin permiso, la misma excepción se traduce a 403.
/// </summary>
public class Authorization_Tests : SmartPantryTestBase<SmartPantryRealAuthorizationTestModule>
{
    private static readonly Guid CommonUserId = Guid.Parse("7a3c5e9b-1d2f-4b6a-8c0e-5f4d3b2a1c9e");

    private readonly ICurrentPrincipalAccessor _principalAccessor;

    public Authorization_Tests()
    {
        _principalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    [Fact]
    public async Task Should_Reject_Anonymous_Access_To_Private_Endpoints()
    {
        using (BeAnonymous())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                GetRequiredService<IPantryItemAppService>().GetListAsync(new GetPantryItemListDto()));
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                GetRequiredService<IProductNoteAppService>().GetAsync(Guid.NewGuid()));
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                GetRequiredService<IDietaryPreferenceAppService>().GetAsync());
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                GetRequiredService<IProfilePhotoAppService>().DeleteAsync());
        }
    }

    [Fact]
    public async Task Should_Let_An_Authenticated_User_Into_Their_Own_Data()
    {
        using (BeCommonUser())
        {
            var result = await GetRequiredService<IPantryItemAppService>().GetListAsync(new GetPantryItemListDto());

            result.TotalCount.ShouldBe(0);
        }
    }

    [Fact]
    public async Task Should_Reject_Metrics_For_A_User_Without_The_Permission()
    {
        using (BeCommonUser())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                GetRequiredService<IIntegrationMetricsAppService>().GetAsync(new GetIntegrationMetricsInput()));
        }
    }

    [Fact]
    public async Task Should_Allow_Metrics_For_The_Admin_Role()
    {
        // DbMigrator (y el seeding de las pruebas) le da al rol admin todos los permisos.
        using (_principalAccessor.Change(new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString()),
            new Claim(AbpClaimTypes.UserName, "admin"),
            new Claim(AbpClaimTypes.Role, "admin")
        }, authenticationType: "Test"))))
        {
            var metrics = await GetRequiredService<IIntegrationMetricsAppService>()
                .GetAsync(new GetIntegrationMetricsInput());

            metrics.TotalCalls.ShouldBe(0);
        }
    }

    [Fact]
    public async Task Should_Reject_Metrics_For_An_Anonymous_User()
    {
        using (BeAnonymous())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                GetRequiredService<IIntegrationMetricsAppService>().GetAsync(new GetIntegrationMetricsInput()));
        }
    }

    // Sin identidad autenticada: es lo que ve el servidor cuando el pedido llega sin token.
    private IDisposable BeAnonymous()
    {
        return _principalAccessor.Change(new ClaimsPrincipal(new ClaimsIdentity()));
    }

    // Con sesión (identidad autenticada) y sin el rol de administrador.
    private IDisposable BeCommonUser()
    {
        return _principalAccessor.Change(new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(AbpClaimTypes.UserId, CommonUserId.ToString()),
            new Claim(AbpClaimTypes.UserName, "usuario-comun")
        }, authenticationType: "Test")));
    }
}
