using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Volo.Abp.Auditing;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.FeatureManagement;
using Volo.Abp.OpenIddict.Applications;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Modularity;

namespace SmartPantry.InMemory;

/// <summary>
/// Módulo de las pruebas unitarias: el mismo que <see cref="SmartPantryApplicationTestModule"/>, con
/// repositorios en memoria en lugar de EF Core. Lo usan las clases InMemory*_Tests; las clases
/// EfCore*_Tests corren las mismas pruebas contra SQLite como pruebas de integración.
/// </summary>
[DependsOn(typeof(SmartPantryApplicationTestModule))]
public class SmartPantryApplicationUnitTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Igual que el módulo de pruebas de EF: los permisos y las features no se guardan en una base.
        Configure<FeatureManagementOptions>(options =>
        {
            options.SaveStaticFeaturesToDatabase = false;
            options.IsDynamicFeatureStoreEnabled = false;
        });
        Configure<PermissionManagementOptions>(options =>
        {
            options.SaveStaticPermissionsToDatabase = false;
            options.IsDynamicPermissionStoreEnabled = false;
        });

        // Una lista por tipo de entidad, compartida por todos los repositorios de la misma prueba.
        context.Services.AddSingleton<InMemoryDataStore>();

        context.Services.AddTransient(typeof(IRepository<,>), typeof(InMemoryRepository<,>));
        context.Services.AddTransient(typeof(IReadOnlyRepository<,>), typeof(InMemoryRepository<,>));
        context.Services.AddTransient(typeof(IBasicRepository<,>), typeof(InMemoryRepository<,>));
        context.Services.AddTransient(typeof(IReadOnlyBasicRepository<,>), typeof(InMemoryRepository<,>));

        // Sin base no hay datos iniciales que sembrar (usuarios, roles, clientes de login): cada prueba
        // crea lo que necesita.
        context.Services.Replace(ServiceDescriptor.Singleton(Substitute.For<IDataSeeder>()));

        // Tampoco hay tabla de auditoría: el registro de auditoría de ABP no se guarda.
        context.Services.Replace(ServiceDescriptor.Singleton(Substitute.For<IAuditingStore>()));

        // ABP busca las aplicaciones de OpenIddict al iniciar la gestión de permisos; en estas pruebas no hay ninguna.
        context.Services.AddSingleton(Substitute.For<IOpenIddictApplicationRepository>());

        // Los permisos se leen de las definiciones del código, no de la base (store dinámico apagado arriba).
        context.Services.AddSingleton(Substitute.For<IPermissionGroupDefinitionRecordRepository>());
        context.Services.AddSingleton(Substitute.For<IPermissionDefinitionRecordRepository>());
    }
}
