using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SmartPantry.ProfilePhotos;

/// <summary>
/// RF-02: foto de perfil opcional del usuario. Hay una sola por usuario (índice único en UserId) y se
/// guarda en la base: evita sumar el módulo BLOB Storing por un único archivo chico.
/// El tipo se decide por los primeros bytes del archivo (su "firma"), no por la extensión ni por el
/// Content-Type, porque los dos los controla el cliente.
/// </summary>
public class ProfilePhoto : BasicAggregateRoot<Guid>
{
    // Propietario persistido: el AppService lo toma siempre de ICurrentUser, nunca de la petición.
    public Guid UserId { get; private set; }

    public string ContentType { get; private set; } = null!;

    public byte[] Content { get; private set; } = null!;

    // Constructor privado para Entity Framework Core
    private ProfilePhoto()
    {
    }

    public ProfilePhoto(Guid id, Guid userId, byte[] content)
        : base(id)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("La foto debe pertenecer a un usuario.", nameof(userId));
        }

        UserId = userId;
        SetContent(content);
    }

    /// <summary>
    /// Reemplaza la imagen. Valida tamaño y firma; si no es válida lanza una BusinessException con
    /// mensaje localizado y la foto anterior queda como estaba.
    /// </summary>
    public void SetContent(byte[] content)
    {
        Check.NotNull(content, nameof(content));

        if (content.Length == 0 || content.Length > ProfilePhotoConsts.MaxSizeInBytes)
        {
            throw InvalidImage();
        }

        ContentType = DetectContentType(content) ?? throw InvalidImage();
        Content = content;
    }

    /// <summary>
    /// Devuelve el tipo MIME según la firma del archivo, o null si no es JPEG, PNG ni WebP.
    /// Firmas: JPEG FF D8 FF; PNG 89 50 4E 47; WebP "RIFF" + 4 bytes de tamaño + "WEBP".
    /// </summary>
    public static string? DetectContentType(ReadOnlySpan<byte> content)
    {
        if (content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF)
        {
            return ProfilePhotoConsts.Jpeg;
        }

        if (content.Length >= 4 && content[0] == 0x89 && content[1] == 0x50 && content[2] == 0x4E && content[3] == 0x47)
        {
            return ProfilePhotoConsts.Png;
        }

        if (content.Length >= 12
            && content[..4].SequenceEqual("RIFF"u8)
            && content.Slice(8, 4).SequenceEqual("WEBP"u8))
        {
            return ProfilePhotoConsts.WebP;
        }

        return null;
    }

    private static BusinessException InvalidImage()
    {
        return new BusinessException(SmartPantryDomainErrorCodes.InvalidProfilePhoto)
            .WithData("maxKb", ProfilePhotoConsts.MaxSizeInBytes / 1024);
    }
}
