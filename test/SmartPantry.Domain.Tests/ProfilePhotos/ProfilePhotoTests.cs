using System;
using System.Text;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SmartPantry.ProfilePhotos;

public class ProfilePhotoTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    internal static byte[] Jpeg(int size = 16) => WithHeader(size, 0xFF, 0xD8, 0xFF, 0xE0);

    internal static byte[] Png(int size = 16) => WithHeader(size, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A);

    internal static byte[] WebP(int size = 16) => WithHeader(size, (byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0, (byte)'W', (byte)'E', (byte)'B', (byte)'P');

    private static byte[] WithHeader(int size, params byte[] header)
    {
        var content = new byte[Math.Max(size, header.Length)];
        header.CopyTo(content, 0);
        return content;
    }

    [Fact]
    public void Detecta_JPEG_PNG_Y_WebP_Por_Sus_Primeros_Bytes()
    {
        new ProfilePhoto(Guid.NewGuid(), UserId, Jpeg()).ContentType.ShouldBe(ProfilePhotoConsts.Jpeg);
        new ProfilePhoto(Guid.NewGuid(), UserId, Png()).ContentType.ShouldBe(ProfilePhotoConsts.Png);
        new ProfilePhoto(Guid.NewGuid(), UserId, WebP()).ContentType.ShouldBe(ProfilePhotoConsts.WebP);
    }

    [Fact]
    public void Acepta_El_Tamano_Maximo()
    {
        var photo = new ProfilePhoto(Guid.NewGuid(), UserId, Png(ProfilePhotoConsts.MaxSizeInBytes));

        photo.Content.Length.ShouldBe(ProfilePhotoConsts.MaxSizeInBytes);
    }

    [Fact]
    public void Rechaza_Un_Archivo_De_Mas_De_512_KB()
    {
        var ex = Should.Throw<BusinessException>(
            () => new ProfilePhoto(Guid.NewGuid(), UserId, Jpeg(ProfilePhotoConsts.MaxSizeInBytes + 1)));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.InvalidProfilePhoto);
    }

    [Fact]
    public void Rechaza_Un_Texto_Aunque_Se_Llame_png()
    {
        // Un .txt renombrado a .png: la extensión no importa, sólo el contenido.
        var text = Encoding.UTF8.GetBytes("esto no es una imagen, aunque el archivo se llame foto.png");

        var ex = Should.Throw<BusinessException>(() => new ProfilePhoto(Guid.NewGuid(), UserId, text));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.InvalidProfilePhoto);
    }

    [Fact]
    public void Rechaza_Un_Archivo_Vacio()
    {
        Should.Throw<BusinessException>(() => new ProfilePhoto(Guid.NewGuid(), UserId, Array.Empty<byte>()));
    }

    [Fact]
    public void Un_Archivo_Invalido_No_Cambia_La_Foto_Anterior()
    {
        var photo = new ProfilePhoto(Guid.NewGuid(), UserId, Jpeg());

        Should.Throw<BusinessException>(() => photo.SetContent(Encoding.UTF8.GetBytes("texto")));

        photo.ContentType.ShouldBe(ProfilePhotoConsts.Jpeg);
        photo.Content.ShouldBe(Jpeg());
    }

    [Fact]
    public void Reemplaza_La_Imagen_Y_Su_Tipo()
    {
        var photo = new ProfilePhoto(Guid.NewGuid(), UserId, Jpeg());

        photo.SetContent(Png());

        photo.ContentType.ShouldBe(ProfilePhotoConsts.Png);
        photo.Content.ShouldBe(Png());
    }

    [Fact]
    public void Exige_Usuario()
    {
        Should.Throw<ArgumentException>(() => new ProfilePhoto(Guid.NewGuid(), Guid.Empty, Jpeg()));
    }
}
