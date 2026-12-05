using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.Pantries;
using SmartPantry.Products;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Security.Claims;
using Volo.Abp.Validation;
using Xunit;
using Volo.Abp.Modularity;

namespace SmartPantry.ProductNotes;

// Parte 4: notas privadas (RF-14, HU-06, regla 3). Las pruebas usan AlwaysAllowAuthorizationService:
// comprueban que cada usuario sólo ve y cambia lo suyo, no el 401 sin token (se verifica desde Swagger).
public abstract class ProductNoteAppService_Tests<TStartupModule> : SmartPantryApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    // Usuario de FakeCurrentPrincipalAccessor
    private static readonly Guid CurrentUserId = Guid.Parse("2e701e62-0953-4dd3-910b-dc6cc93ccb0d");
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private readonly IProductNoteAppService _noteAppService;
    private readonly IPantryItemAppService _pantryItemAppService;
    private readonly IRepository<ProductNote, Guid> _noteRepository;
    private readonly IRepository<Pantry, Guid> _pantryRepository;
    private readonly IRepository<Product, Guid> _productRepository;
    private readonly ICurrentPrincipalAccessor _principalAccessor;

    protected ProductNoteAppService_Tests()
    {
        _noteAppService = GetRequiredService<IProductNoteAppService>();
        _pantryItemAppService = GetRequiredService<IPantryItemAppService>();
        _noteRepository = GetRequiredService<IRepository<ProductNote, Guid>>();
        _pantryRepository = GetRequiredService<IRepository<Pantry, Guid>>();
        _productRepository = GetRequiredService<IRepository<Product, Guid>>();
        _principalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    [Fact]
    public async Task Should_Save_And_Read_A_Note_About_A_Product_Of_The_Pantry()
    {
        var product = await CreateProductAsync("Galletitas");
        await CreateItemAsync(CurrentUserId, product.Id);

        var saved = await _noteAppService.UpdateAsync(product.Id, new UpdateProductNoteDto { Text = "  comprar la versión sin TACC " });
        var read = await _noteAppService.GetAsync(product.Id);

        saved.Text.ShouldBe("comprar la versión sin TACC");
        read.ProductId.ShouldBe(product.Id);
        read.Text.ShouldBe("comprar la versión sin TACC");
        read.LastModificationTime.ShouldNotBeNull();
    }

    [Fact]
    public async Task Should_Return_No_Text_When_There_Is_No_Note_Yet()
    {
        var product = await CreateProductAsync("Arroz");
        await CreateItemAsync(CurrentUserId, product.Id);

        var read = await _noteAppService.GetAsync(product.Id);

        read.ProductId.ShouldBe(product.Id);
        read.Text.ShouldBeNull();
        read.LastModificationTime.ShouldBeNull();
    }

    [Fact]
    public async Task Should_Update_The_Same_Note_When_Saved_Twice()
    {
        var product = await CreateProductAsync("Yerba");
        await CreateItemAsync(CurrentUserId, product.Id);

        await _noteAppService.UpdateAsync(product.Id, new UpdateProductNoteDto { Text = "comprar la de 1 kg" });
        await _noteAppService.UpdateAsync(product.Id, new UpdateProductNoteDto { Text = "comprar la de 500 g" });

        var notes = await NotesOfAsync(product.Id);
        notes.Count.ShouldBe(1);
        notes[0].Text.ShouldBe("comprar la de 500 g");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Should_Delete_The_Note_When_Saving_Empty_Text(string? text)
    {
        var product = await CreateProductAsync("Leche");
        await CreateItemAsync(CurrentUserId, product.Id);
        await _noteAppService.UpdateAsync(product.Id, new UpdateProductNoteDto { Text = "no volver a comprar" });

        var result = await _noteAppService.UpdateAsync(product.Id, new UpdateProductNoteDto { Text = text });

        result.Text.ShouldBeNull();
        (await NotesOfAsync(product.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Reject_A_Text_Longer_Than_The_Maximum()
    {
        var product = await CreateProductAsync("Leche");
        await CreateItemAsync(CurrentUserId, product.Id);
        await _noteAppService.UpdateAsync(product.Id, new UpdateProductNoteDto { Text = "nota anterior" });

        await Should.ThrowAsync<AbpValidationException>(() => _noteAppService.UpdateAsync(product.Id,
            new UpdateProductNoteDto { Text = new string('a', ProductNoteConsts.MaxTextLength + 1) }));

        (await NotesOfAsync(product.Id)).Single().Text.ShouldBe("nota anterior");
    }

    [Fact]
    public async Task Should_Delete_The_Own_Note()
    {
        var product = await CreateProductAsync("Leche");
        await CreateItemAsync(CurrentUserId, product.Id);
        await _noteAppService.UpdateAsync(product.Id, new UpdateProductNoteDto { Text = "no volver a comprar" });

        await _noteAppService.DeleteAsync(product.Id);
        await _noteAppService.DeleteAsync(product.Id); // borrar sin nota no falla

        (await _noteAppService.GetAsync(product.Id)).Text.ShouldBeNull();
    }

    [Fact]
    public async Task Should_Respond_Not_Found_For_A_Product_Outside_The_Own_Pantry()
    {
        var notInAnyPantry = await CreateProductAsync("Fideos");
        var inAnotherPantry = await CreateProductAsync("Queso");
        await CreateItemAsync(OtherUserId, inAnotherPantry.Id);

        foreach (var productId in new[] { notInAnyPantry.Id, inAnotherPantry.Id, Guid.NewGuid() })
        {
            await Should.ThrowAsync<EntityNotFoundException>(() => _noteAppService.GetAsync(productId));
            await Should.ThrowAsync<EntityNotFoundException>(() =>
                _noteAppService.UpdateAsync(productId, new UpdateProductNoteDto { Text = "nota" }));
            await Should.ThrowAsync<EntityNotFoundException>(() => _noteAppService.DeleteAsync(productId));
        }

        (await WithUnitOfWorkAsync(() => _noteRepository.GetListAsync())).ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Keep_Each_Users_Note_Private()
    {
        var product = await CreateProductAsync("Café");
        await CreateItemAsync(CurrentUserId, product.Id);
        await CreateItemAsync(OtherUserId, product.Id);
        await _noteAppService.UpdateAsync(product.Id, new UpdateProductNoteDto { Text = "nota del usuario actual" });

        using (ChangeUser(OtherUserId))
        {
            // El otro usuario no ve la nota ajena y puede tener la suya sobre el mismo producto.
            (await _noteAppService.GetAsync(product.Id)).Text.ShouldBeNull();
            await _noteAppService.UpdateAsync(product.Id, new UpdateProductNoteDto { Text = "nota del otro usuario" });

            // Borrar la propia no toca la ajena.
            await _noteAppService.DeleteAsync(product.Id);
        }

        (await _noteAppService.GetAsync(product.Id)).Text.ShouldBe("nota del usuario actual");
        var notes = await NotesOfAsync(product.Id);
        notes.Single().OwnerId.ShouldBe(CurrentUserId);
    }

    [Fact]
    public async Task Should_Keep_The_Note_After_Consuming_Or_Deleting_The_Item()
    {
        var product = await CreateProductAsync("Mermelada");
        var firstItem = await CreateItemAsync(CurrentUserId, product.Id);
        await _noteAppService.UpdateAsync(product.Id, new UpdateProductNoteDto { Text = "no volver a comprar" });

        // Consumido: el producto sigue en la despensa como historial y la nota se puede leer.
        await _pantryItemAppService.ConsumeAsync(firstItem);
        (await _noteAppService.GetAsync(product.Id)).Text.ShouldBe("no volver a comprar");

        // Eliminado: la nota se conserva en la base...
        await _pantryItemAppService.DeleteAsync(firstItem);
        (await NotesOfAsync(product.Id)).Single().Text.ShouldBe("no volver a comprar");

        // ...y vuelve a aparecer si el producto se agrega otra vez.
        var again = await _pantryItemAppService.CreateAsync(new CreatePantryItemDto { ProductId = product.Id });
        again.Note.ShouldBe("no volver a comprar");
    }

    [Fact]
    public async Task Should_List_The_Own_Note_In_Every_Item_Of_The_Product()
    {
        var withNote = await CreateProductAsync("Leche");
        var withoutNote = await CreateProductAsync("Arroz");
        var first = await CreateItemAsync(CurrentUserId, withNote.Id);
        var second = await CreateItemAsync(CurrentUserId, withNote.Id);
        var other = await CreateItemAsync(CurrentUserId, withoutNote.Id);
        await _noteAppService.UpdateAsync(withNote.Id, new UpdateProductNoteDto { Text = "comprar descremada" });

        // La nota de otro usuario sobre el producto sin nota propia no aparece.
        await CreateItemAsync(OtherUserId, withoutNote.Id);
        using (ChangeUser(OtherUserId))
        {
            await _noteAppService.UpdateAsync(withoutNote.Id, new UpdateProductNoteDto { Text = "nota ajena" });
        }

        var items = (await _pantryItemAppService.GetListAsync(new GetPantryItemListDto())).Items.ToDictionary(i => i.Id);

        items[first].Note.ShouldBe("comprar descremada");
        items[second].Note.ShouldBe("comprar descremada"); // dos ítems del mismo producto comparten la nota
        items[other].Note.ShouldBeNull();
        (await _pantryItemAppService.GetAsync(first)).Note.ShouldBe("comprar descremada");
    }

    private async Task<Product> CreateProductAsync(string name)
    {
        return await WithUnitOfWorkAsync(() =>
            _productRepository.InsertAsync(new Product(Guid.NewGuid(), name, "Marca"), autoSave: true));
    }

    private async Task<Guid> CreateItemAsync(Guid ownerId, Guid productId)
    {
        return await WithUnitOfWorkAsync(async () =>
        {
            var pantry = new Pantry(Guid.NewGuid(), ownerId, "Despensa de prueba");
            var item = pantry.AddItem(Guid.NewGuid(), productId, null);
            await _pantryRepository.InsertAsync(pantry);
            return item.Id;
        });
    }

    private Task<System.Collections.Generic.List<ProductNote>> NotesOfAsync(Guid productId)
    {
        return WithUnitOfWorkAsync(() => _noteRepository.GetListAsync(n => n.ProductId == productId));
    }

    private IDisposable ChangeUser(Guid userId)
    {
        return _principalAccessor.Change(new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(AbpClaimTypes.UserId, userId.ToString()),
            new Claim(AbpClaimTypes.UserName, "otro-usuario")
        })));
    }
}
