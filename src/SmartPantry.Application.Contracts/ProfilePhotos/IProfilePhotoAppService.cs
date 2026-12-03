using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;

namespace SmartPantry.ProfilePhotos;

/// <summary>
/// RF-02: foto de perfil opcional del usuario autenticado. Ningún método recibe un id de usuario:
/// siempre se trabaja con la foto de ICurrentUser (mismo criterio que la regla 3).
/// </summary>
public interface IProfilePhotoAppService : IApplicationService
{
    /// <summary>GET /api/app/profile-photo. Si el usuario no tiene foto responde 404.</summary>
    Task<IRemoteStreamContent> GetAsync();

    /// <summary>
    /// POST /api/app/profile-photo/upload (multipart/form-data, campo "file"). Si ya había foto la
    /// reemplaza. Rechaza archivos de más de 512 KB o que no sean JPEG, PNG ni WebP.
    /// </summary>
    Task UploadAsync(IRemoteStreamContent file);

    /// <summary>DELETE /api/app/profile-photo. Si no había foto, no hace nada.</summary>
    Task DeleteAsync();
}
