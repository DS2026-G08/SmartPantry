namespace SmartPantry.ProfilePhotos;

/// <summary>
/// RF-02: foto de perfil opcional. Una foto por usuario, de hasta 512 KB y sólo JPEG, PNG o WebP.
/// </summary>
public static class ProfilePhotoConsts
{
    public const int MaxSizeInBytes = 512 * 1024;

    public const int MaxContentTypeLength = 32;

    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";
    public const string WebP = "image/webp";
}
