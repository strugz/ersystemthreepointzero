using System.IO.Compression;
using Microsoft.AspNetCore.ResponseCompression;

namespace ERFWeb.Api.Middleware;

/// <summary>
/// Brotli or gzip for JSON and CSV responses, which cross the shared 100 Mbps link; nginx in front does not compress.
/// Requests reach Kestrel marked as HTTPS (X-Forwarded-Proto or the cross-site scheme fix), so compression is enabled
/// for HTTPS. <c>/api/auth</c> (sign-in, the session user, the antiforgery token) is never compressed, so a secret is
/// never compressed next to text a third party controls (BREACH). PDFs and images are already compressed and their
/// types are not listed. The fastest level keeps the CPU cost low on the shared server.
/// </summary>
public static class ResponseCompressionSetup
{
    public static readonly PathString ExcludedPrefix = new("/api/auth");

    public static IServiceCollection AddErfWebResponseCompression(this IServiceCollection services) =>
        services
            .AddResponseCompression(Configure)
            .Configure<BrotliCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest)
            .Configure<GzipCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);

    public static void Configure(ResponseCompressionOptions options)
    {
        options.EnableForHttps = true;
        options.Providers.Add<BrotliCompressionProvider>();
        options.Providers.Add<GzipCompressionProvider>();
        options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["application/problem+json", "text/csv"]);
    }

    public static bool ShouldCompress(PathString path) =>
        !path.StartsWithSegments(ExcludedPrefix, StringComparison.OrdinalIgnoreCase);

    public static IApplicationBuilder UseErfWebResponseCompression(this IApplicationBuilder app) =>
        app.UseWhen(context => ShouldCompress(context.Request.Path), branch => branch.UseResponseCompression());
}
