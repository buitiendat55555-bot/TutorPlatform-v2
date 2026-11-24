using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.Infrastructure.Files;

public static class StorageServiceCollectionExtensions
{
    /// <summary>
    /// Kho file theo <c>Storage:Provider</c> (mặc định Local). Cloudinary chỉ bật khi đặt rõ; URL lấy từ
    /// <c>Storage:Cloudinary:Url</c> hoặc biến môi trường <c>CLOUDINARY_URL</c>; sai/thiếu ⇒ khởi động thất bại
    /// (không bao giờ ghi secret vào thông báo).
    /// </summary>
    public static IServiceCollection AddStorage(this IServiceCollection services)
    {
        services
            .AddOptions<StorageOptions>()
            .BindConfiguration(StorageOptions.SectionName)
            .PostConfigure<IConfiguration>(
                (o, configuration) =>
                    o.Cloudinary.Url = string.IsNullOrWhiteSpace(o.Cloudinary.Url)
                        ? configuration["CLOUDINARY_URL"]
                        : o.Cloudinary.Url
            )
            .Validate(
                o =>
                    o.Provider != StorageProvider.Cloudinary
                    || (
                        CloudinaryCredentials.TryParse(o.Cloudinary.Url, out _)
                        && IsHttpUrl(o.Cloudinary.ApiBaseUrl)
                        && IsHttpUrl(o.Cloudinary.DeliveryBaseUrl)
                        && o.Cloudinary.TimeoutSeconds is >= 1 and <= 600
                    ),
                "Storage:Provider = Cloudinary cần CLOUDINARY_URL (hoặc Storage:Cloudinary:Url) dạng "
                    + "cloudinary://api_key:api_secret@cloud_name — đặt bằng biến môi trường."
            )
            .ValidateOnStart();

        services.AddHttpClient(
            CloudinaryFileStorage.HttpClientName,
            (sp, client) =>
                client.Timeout = TimeSpan.FromSeconds(
                    sp.GetRequiredService<
                        IOptions<StorageOptions>
                    >().Value.Cloudinary.TimeoutSeconds
                )
        );
        services.TryAddSingleton<IFileStorage>(sp =>
            sp.GetRequiredService<IOptions<StorageOptions>>().Value.Provider switch
            {
                StorageProvider.Cloudinary =>
                    ActivatorUtilities.CreateInstance<CloudinaryFileStorage>(sp),
                StorageProvider.Database => ActivatorUtilities.CreateInstance<DatabaseFileStorage>(
                    sp
                ),
                _ => ActivatorUtilities.CreateInstance<LocalFileStorage>(sp),
            }
        );
        return services;
    }

    private static bool IsHttpUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
