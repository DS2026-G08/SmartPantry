using Microsoft.EntityFrameworkCore;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using SmartPantry.Authors;
using SmartPantry.Books;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using SmartPantry.IntegrationMetrics;
using SmartPantry.Pantries;
using SmartPantry.Preferences;
using SmartPantry.ProductNotes;
using SmartPantry.Products;

namespace SmartPantry.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ConnectionStringName("Default")]
public class SmartPantryDbContext :
    AbpDbContext<SmartPantryDbContext>,
    IIdentityDbContext
{
    /* Add DbSet properties for your Aggregate Roots / Entities here. */

    public DbSet<Author> Authors { get; set; }

    public DbSet<Book> Books { get; set; }

    public DbSet<Product> Products { get; set; } = null!;

    public DbSet<Pantry> Pantries { get; set; } = null!;

    public DbSet<PantryItemWarning> PantryItemWarnings { get; set; } = null!;

    public DbSet<DietaryPreference> DietaryPreferences { get; set; } = null!;

    public DbSet<PreferenceWarning> PreferenceWarnings { get; set; } = null!;

    public DbSet<ProductNote> ProductNotes { get; set; } = null!;

    public DbSet<ExternalApiCall> ExternalApiCalls { get; set; } = null!;

    #region Entities from the modules

    /* Notice: We only implemented IIdentityProDbContext 
     * and replaced them for this DbContext. This allows you to perform JOIN
     * queries for the entities of these modules over the repositories easily. You
     * typically don't need that for other modules. But, if you need, you can
     * implement the DbContext interface of the needed module and use ReplaceDbContext
     * attribute just like IIdentityProDbContext .
     *
     * More info: Replacing a DbContext of a module ensures that the related module
     * uses this DbContext on runtime. Otherwise, it will use its own DbContext class.
     */

    // Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }

    #endregion

    public SmartPantryDbContext(DbContextOptions<SmartPantryDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        /* Include modules to your migration db context */

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureFeatureManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureBlobStoring();

        builder.Entity<Author>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "Authors",
                SmartPantryConsts.DbSchema);
            b.ConfigureByConvention(); //auto configure for the base class props
            b.Property(x => x.Name).IsRequired().HasMaxLength(AuthorConsts.MaxNameLength);
            b.Property(x => x.ShortBio).HasMaxLength(AuthorConsts.MaxShortBioLength);
        });

        builder.Entity<Book>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "Books",
                SmartPantryConsts.DbSchema);
            b.ConfigureByConvention(); //auto configure for the base class props
            b.Property(x => x.Name).IsRequired().HasMaxLength(128);
            b.HasOne<Author>().WithMany().HasForeignKey(x => x.AuthorId).IsRequired();
        });

        /* Configure your own tables/entities inside here */

        //builder.Entity<YourEntity>(b =>
        //{
        //    b.ToTable(SmartPantryConsts.DbTablePrefix + "YourEntities", SmartPantryConsts.DbSchema);
        //    b.ConfigureByConvention(); //auto configure for the base class props
        //    //...
        //});
        builder.Entity<Product>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "Products", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(ProductConsts.MaxNameLength);

            // RF-09: la marca es opcional porque el catálogo externo no siempre la informa.
            b.Property(x => x.Brand)
                .HasMaxLength(ProductConsts.MaxBrandLength);

            b.Property(x => x.Barcode)
                .HasMaxLength(ProductConsts.MaxBarcodeLength);

            // Regla de negocio 4 / RF-08: un código de barras identifica a un único producto.
            // El filtro permite varios productos sin código.
            b.HasIndex(x => x.Barcode)
                .IsUnique()
                .HasFilter("[Barcode] IS NOT NULL");

            // Datos del catálogo externo (RF-07)
            b.Property(x => x.ImageUrl).HasMaxLength(ProductConsts.MaxImageUrlLength);
            b.Property(x => x.Categories).HasMaxLength(ProductConsts.MaxCategoriesLength);
            b.Property(x => x.Ingredients).HasMaxLength(ProductConsts.MaxIngredientsLength);
            b.Property(x => x.Allergens).HasMaxLength(ProductConsts.MaxAllergensLength);
            b.Property(x => x.NutriScore).HasMaxLength(1);
        });

        // TP08: modelo mínimo de despensa y advertencias de vencimiento (RF-15)
        builder.Entity<Pantry>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "Pantries", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(PantryConsts.MaxNameLength);

            b.HasIndex(x => x.OwnerId);

            b.HasMany(x => x.Items)
                .WithOne()
                .HasForeignKey(x => x.PantryId)
                .IsRequired();
        });

        builder.Entity<PantryItem>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "PantryItems", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            // TP10: datos opcionales del ítem
            b.Property(x => x.Quantity)
                .HasPrecision(PantryItemConsts.QuantityPrecision, PantryItemConsts.QuantityScale);

            b.Property(x => x.Unit)
                .HasMaxLength(PantryItemConsts.MaxUnitLength);

            // Un producto que está en alguna despensa no se puede borrar.
            b.HasOne<Product>()
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            // Filtro que usa el worker en cada ejecución.
            b.HasIndex(x => new { x.Status, x.ExpirationDate });
        });

        builder.Entity<PantryItemWarning>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "PantryItemWarnings", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            b.HasOne<PantryItem>()
                .WithMany()
                .HasForeignKey(x => x.PantryItemId)
                .IsRequired();

            // Clave lógica: una sola advertencia por ítem y tipo, aunque dos ejecuciones se superpongan.
            b.HasIndex(x => new { x.PantryItemId, x.Type })
                .IsUnique();
        });

        // Parte 2: preferencias alimentarias (RF-03) y advertencias informativas (RF-12)
        builder.Entity<DietaryPreference>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "DietaryPreferences", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            // Una sola fila de preferencias por usuario.
            b.HasIndex(x => x.UserId).IsUnique();

            b.Property(x => x.WatchedAllergens)
                .IsRequired()
                .HasMaxLength(DietaryPreferenceConsts.MaxWatchedAllergensLength);

            b.Property(x => x.WatchedIngredients)
                .IsRequired()
                .HasMaxLength(DietaryPreferenceConsts.MaxWatchedIngredientsLength);
        });

        builder.Entity<PreferenceWarning>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "PreferenceWarnings", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            // Si se elimina el ítem, su advertencia ya no tiene sentido.
            b.HasOne<PantryItem>()
                .WithMany()
                .HasForeignKey(x => x.PantryItemId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            // Clave lógica: una sola advertencia de preferencias por ítem.
            b.HasIndex(x => x.PantryItemId).IsUnique();

            b.Property(x => x.MatchedAllergens)
                .IsRequired()
                .HasMaxLength(DietaryPreferenceConsts.MaxWatchedAllergensLength);

            b.Property(x => x.MatchedIngredients)
                .IsRequired()
                .HasMaxLength(DietaryPreferenceConsts.MaxWatchedIngredientsLength);
        });

        // Parte 4: notas privadas sobre productos de la despensa (RF-14)
        builder.Entity<ProductNote>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "ProductNotes", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Text)
                .IsRequired()
                .HasMaxLength(ProductNoteConsts.MaxTextLength);

            // Clave lógica: una sola nota por usuario y producto. También sirve para buscar
            // las notas del usuario actual al listar la despensa.
            b.HasIndex(x => new { x.OwnerId, x.ProductId })
                .IsUnique();

            // Si el producto se elimina del catálogo, sus notas ya no tienen sentido.
            b.HasOne<Product>()
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Parte 5: llamadas a Open Food Facts para las métricas del administrador (HU-05)
        builder.Entity<ExternalApiCall>(b =>
        {
            b.ToTable(SmartPantryConsts.DbTablePrefix + "ExternalApiCalls", SmartPantryConsts.DbSchema);
            b.ConfigureByConvention();

            // Todas las consultas de métricas filtran por período.
            b.HasIndex(x => x.CreationTime);
        });
    }
}
