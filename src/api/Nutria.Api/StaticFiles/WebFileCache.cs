using Microsoft.AspNetCore.StaticFiles;

namespace Nutria.Api.StaticFiles;

/// <summary>
/// Build files have a hash in the name and never change. The page must always be checked again, because after a
/// deploy an old copy would point to files that no longer exist.
/// </summary>
public static class WebFileCache
{
    public static void Apply(StaticFileResponseContext context) =>
        context.Context.Response.Headers.CacheControl =
            context.Context.Request.Path.StartsWithSegments("/assets")
                ? "public, max-age=31536000, immutable"
                : "no-cache";
}
