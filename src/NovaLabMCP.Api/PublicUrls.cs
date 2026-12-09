using System.Text.RegularExpressions;

namespace NovaLabMCP.Api;

public static partial class PublicUrls
{
    public const int MaxUrlLength = 300;

    public static string Base(HttpRequest request) => Base(
        request.Headers["X-Forwarded-Proto"].FirstOrDefault(),
        request.Headers["X-Forwarded-Host"].FirstOrDefault(),
        request.Headers["X-Forwarded-Prefix"].FirstOrDefault(),
        request.Scheme,
        request.Host.Value);

    public static string Base(string? forwardedProto, string? forwardedHost, string? forwardedPrefix, string scheme, string? host) =>
        Origin(forwardedProto, forwardedHost, scheme, host) + (forwardedPrefix is not null && PrefixPattern().IsMatch(forwardedPrefix) ? forwardedPrefix : string.Empty);

    public static string Origin(HttpRequest request) => Origin(
        request.Headers["X-Forwarded-Proto"].FirstOrDefault(),
        request.Headers["X-Forwarded-Host"].FirstOrDefault(),
        request.Scheme,
        request.Host.Value);

    public static string Origin(string? forwardedProto, string? forwardedHost, string scheme, string? host)
    {
        var proto = FirstValue(forwardedProto)?.ToLowerInvariant() is "http" or "https" ? FirstValue(forwardedProto)!.ToLowerInvariant() : scheme;
        var publicHost = FirstValue(forwardedHost) is { } candidate && candidate.Length <= 255 && HostPattern().IsMatch(candidate)
            ? candidate
            : string.IsNullOrEmpty(host) ? "localhost" : host;
        return $"{proto}://{publicHost}";
    }

    public static string Endpoint(HttpRequest request) =>
        Limit(Base(request) + request.PathBase.Value + request.Path.Value);

    public static bool IsAllowedOrigin(string origin, IEnumerable<string> allowedOrigins) =>
        allowedOrigins.Any(allowed => Matches(origin, allowed));

    public static string Limit(string value) => value.Length <= MaxUrlLength ? value : value[..MaxUrlLength];

    private static bool Matches(string origin, string? allowed) =>
        !string.IsNullOrWhiteSpace(allowed) &&
        string.Equals(origin.Trim().TrimEnd('/'), allowed.Trim().TrimEnd('/'), StringComparison.OrdinalIgnoreCase);

    private static string? FirstValue(string? header) => header?.Split(',')[0].Trim();

    [GeneratedRegex("^(/[A-Za-z0-9._~-]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex PrefixPattern();

    [GeneratedRegex(@"^(?:\[[0-9A-Fa-f:.]+\]|[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)*)(?::[0-9]{1,5})?$", RegexOptions.CultureInvariant)]
    private static partial Regex HostPattern();
}

public static class McpRequestContext
{
    private static readonly AsyncLocal<string?> CurrentUrl = new();

    // Stateless Streamable HTTP runs tools inside the HTTP request, so the endpoint URL flows to McpActivityBuffer.Track.
    public static string? Url
    {
        get => CurrentUrl.Value;
        set => CurrentUrl.Value = value;
    }
}
