using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Content;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.ProfilePhotos;

/// <summary>
/// RF-02: foto de perfil opcional. La foto se busca siempre con el UserId de ICurrentUser; ningún
/// endpoint recibe un id de usuario, así nadie puede leer ni cambiar la foto de otro.
/// </summary>
[Authorize]
public class ProfilePhotoAppService : SmartPantryAppService, IProfilePhotoAppService
{
    private readonly IRepository<ProfilePhoto, Guid> _photoRepository;

    public ProfilePhotoAppService(IRepository<ProfilePhoto, Guid> photoRepository)
    {
        _photoRepository = photoRepository;
    }

    public async Task<IRemoteStreamContent> GetAsync()
    {
        var photo = await FindOwnPhotoAsync()
            ?? throw new EntityNotFoundException(typeof(ProfilePhoto));

        return new RemoteStreamContent(new MemoryStream(photo.Content), "profile-photo", photo.ContentType);
    }

    public async Task UploadAsync(IRemoteStreamContent file)
    {
        Check.NotNull(file, nameof(file));

        // El dominio valida tamaño y firma; acá sólo se evita leer a memoria un archivo enorme.
        var content = await ReadAtMostAsync(file, ProfilePhotoConsts.MaxSizeInBytes + 1);

        var photo = await FindOwnPhotoAsync();
        if (photo is null)
        {
            // El índice único en UserId protege además contra dos subidas simultáneas.
            photo = new ProfilePhoto(GuidGenerator.Create(), CurrentUser.GetId(), content);
            await _photoRepository.InsertAsync(photo, autoSave: true);
        }
        else
        {
            photo.SetContent(content);
            await _photoRepository.UpdateAsync(photo, autoSave: true);
        }
    }

    public async Task DeleteAsync()
    {
        var photo = await FindOwnPhotoAsync();
        if (photo != null)
        {
            await _photoRepository.DeleteAsync(photo, autoSave: true);
        }
    }

    private async Task<ProfilePhoto?> FindOwnPhotoAsync()
    {
        var userId = CurrentUser.GetId();
        return await _photoRepository.FirstOrDefaultAsync(x => x.UserId == userId);
    }

    /// <summary>
    /// Lee hasta <paramref name="limit"/> bytes. Si el archivo es más grande, devuelve justo ese límite
    /// para que el dominio lo rechace por tamaño sin cargar el resto.
    /// </summary>
    private static async Task<byte[]> ReadAtMostAsync(IRemoteStreamContent file, int limit)
    {
        await using var stream = file.GetStream();
        var buffer = new byte[limit];
        var total = 0;
        int read;
        while (total < limit && (read = await stream.ReadAsync(buffer.AsMemory(total, limit - total))) > 0)
        {
            total += read;
        }

        return buffer.AsSpan(0, total).ToArray();
    }
}
