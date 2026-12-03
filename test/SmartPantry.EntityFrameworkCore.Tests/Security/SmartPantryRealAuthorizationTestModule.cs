using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using SmartPantry.EntityFrameworkCore;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Modularity;

namespace SmartPantry.Security;

/// <summary>
/// Igual que <see cref="SmartPantryEntityFrameworkCoreTestModule"/>, pero con la autorización real de ABP.
/// El resto de las pruebas usa AddAlwaysAllowAuthorization y por eso no puede comprobar un rechazo;
/// este módulo vuelve a registrar los servicios originales para probar [Authorize] y los permisos.
/// </summary>
[DependsOn(typeof(SmartPantryEntityFrameworkCoreTestModule))]
public class SmartPantryRealAuthorizationTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        RestoreRealImplementation(context.Services, typeof(AlwaysAllowAuthorizationService), typeof(AbpAuthorizationService));
        RestoreRealImplementation(context.Services, typeof(AlwaysAllowMethodInvocationAuthorizationService), typeof(MethodInvocationAuthorizationService));
        RestoreRealImplementation(context.Services, typeof(AlwaysAllowPermissionChecker), typeof(PermissionChecker));
    }

    private static void RestoreRealImplementation(IServiceCollection services, Type alwaysAllowType, Type realType)
    {
        var replaced = services.Where(d => d.ImplementationType == alwaysAllowType).ToList();
        foreach (var descriptor in replaced)
        {
            services.Remove(descriptor);
            services.Add(ServiceDescriptor.Transient(descriptor.ServiceType, realType));
        }
    }
}
