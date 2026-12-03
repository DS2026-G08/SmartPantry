using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Content;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Security.Claims;
using Xunit;
using Volo.Abp.Modularity;

namespace SmartPantry.ProfilePhotos;

// Parte 6b: foto de perfil (RF-02, regla 3). Las pruebas usan AlwaysAllowAuthorizationService:
// comprueban que cada usuario sólo ve y cambia su foto, no el 401 sin token (se verifica desde Swagger).
public abstract class ProfilePhotoAppService_Tests<TStartupModule> : SmartPantryApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    // Usuario de FakeCurrentPrincipalAccessor
    private static readonly Guid CurrentUserId = Guid.Parse("2e701e62-0953-4dd3-910b-dc6cc93ccb0d");

    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4 };
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 5, 6, 7 };

    private readonly IProfilePhotoAppService _photoAppService;
    private readonly IRepository<ProfilePhoto, Guid> _photoRepository;
    private readonly ICurrentPrincipalAccessor _principalAccessor;

    protected ProfilePhotoAppService_Tests()
    {
        _photoAppService = GetRequiredService<IProfilePhotoAppService>();
        _photoRepository = GetRequiredService<IRepository<ProfilePhoto, Guid>>();
        _principalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    [Fact]
    public async Task Should_Upload_And_Read_The_Photo()
    {
        await _photoAppService.UploadAsync(File(Jpeg, "foto.jpg"));

        var read = await _photoAppService.GetAsync();

        read.ContentType.ShouldBe(ProfilePhotoConsts.Jpeg);
        (await ReadAllAsync(read)).ShouldBe(Jpeg);
    }

    [Fact]
    public async Task Should_Keep_A_Single_Photo_The_Last_One_When_Uploaded_Twice()
    {
        await _photoAppService.UploadAsync(File(Jpeg, "foto.jpg"));
        await _photoAppService.UploadAsync(File(Png, "otra.png"));

        var photos = await PhotosOfAsync(CurrentUserId);
        photos.Count.ShouldBe(1);
        photos[0].ContentType.ShouldBe(ProfilePhotoConsts.Png);
        photos[0].Content.ShouldBe(Png);
    }

    [Fact]
    public async Task Should_Reject_A_Text_File_Renamed_To_Png_And_Keep_The_Previous_Photo()
    {
        await _photoAppService.UploadAsync(File(Jpeg, "foto.jpg"));

        var ex = await Should.ThrowAsync<BusinessException>(() =>
            _photoAppService.UploadAsync(File(Encoding.UTF8.GetBytes("no soy una imagen"), "foto.png", "image/png")));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.InvalidProfilePhoto);
        (await PhotosOfAsync(CurrentUserId)).ShouldHaveSingleItem().ContentType.ShouldBe(ProfilePhotoConsts.Jpeg);
    }

    [Fact]
    public async Task Should_Reject_A_Photo_Larger_Than_512_Kb()
    {
        var big = new byte[ProfilePhotoConsts.MaxSizeInBytes + 10];
        Jpeg.CopyTo(big, 0);

        await Should.ThrowAsync<BusinessException>(() => _photoAppService.UploadAsync(File(big, "grande.jpg")));

        (await PhotosOfAsync(CurrentUserId)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Not_Show_The_Photo_Of_Another_User()
    {
        var otherUserId = Guid.NewGuid();
        using (ChangeUser(otherUserId))
        {
            await _photoAppService.UploadAsync(File(Png, "ajena.png"));
        }

        // El usuario actual no tiene foto: no ve la del otro.
        await Should.ThrowAsync<EntityNotFoundException>(() => _photoAppService.GetAsync());

        // Y lo que hace el usuario actual no toca la foto del otro.
        await _photoAppService.UploadAsync(File(Jpeg, "propia.jpg"));
        await _photoAppService.DeleteAsync();

        (await PhotosOfAsync(otherUserId)).ShouldHaveSingleItem().Content.ShouldBe(Png);
    }

    [Fact]
    public async Task Should_Delete_The_Photo_And_Then_Return_404()
    {
        await _photoAppService.UploadAsync(File(Jpeg, "foto.jpg"));

        await _photoAppService.DeleteAsync();

        await Should.ThrowAsync<EntityNotFoundException>(() => _photoAppService.GetAsync());
        (await PhotosOfAsync(CurrentUserId)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Do_Nothing_When_Deleting_Without_A_Photo()
    {
        await _photoAppService.DeleteAsync();

        (await PhotosOfAsync(CurrentUserId)).ShouldBeEmpty();
    }

    private static RemoteStreamContent File(byte[] content, string fileName, string contentType = "application/octet-stream")
    {
        // El Content-Type que manda el navegador se ignora: el tipo sale de los primeros bytes.
        return new RemoteStreamContent(new MemoryStream(content), fileName, contentType);
    }

    private static async Task<byte[]> ReadAllAsync(IRemoteStreamContent content)
    {
        await using var stream = content.GetStream();
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory);
        return memory.ToArray();
    }

    private Task<List<ProfilePhoto>> PhotosOfAsync(Guid userId)
    {
        return WithUnitOfWorkAsync(() => _photoRepository.GetListAsync(p => p.UserId == userId));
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
