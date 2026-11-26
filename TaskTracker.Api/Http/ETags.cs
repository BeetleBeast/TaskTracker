namespace TaskTracker.Api.Http;

/// <summary>
/// Turns a row version into what clients see (the <c>version</c> field and the ETag header) and
/// checks an If-Match header against it.
/// </summary>
public static class ETags
{
    /// <summary>The bare token, e.g. <c>00000000000007D1</c>: the ETag without its quotes.</summary>
    public static string Version(byte[] rowVersion) => Convert.ToHexString(rowVersion);

    /// <summary>The ETag header value: the token in double quotes (a strong entity tag).</summary>
    public static string Header(byte[] rowVersion) => $"\"{Version(rowVersion)}\"";

    /// <summary>
    /// Whether an If-Match header lets a write go ahead on a row with this version.
    /// <list type="bullet">
    /// <item>No header, or an empty one: yes. If-Match is optional.</item>
    /// <item><c>*</c>: yes (the row exists, which the caller has already checked).</item>
    /// <item>Otherwise one of the listed tags must equal the current version. Weak tags (<c>W/"..."</c>)
    /// never match, because If-Match uses strong comparison. A bare, unquoted token is accepted as if quoted.</item>
    /// </list>
    /// </summary>
    public static bool IfMatchAllows(string? ifMatch, byte[] rowVersion)
    {
        if (string.IsNullOrWhiteSpace(ifMatch)) return true;

        var current = Version(rowVersion);
        foreach (var raw in ifMatch.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (raw == "*") return true;
            if (raw.StartsWith("W/", StringComparison.Ordinal)) continue;

            var tag = raw.Length >= 2 && raw[0] == '"' && raw[^1] == '"' ? raw[1..^1] : raw;
            if (string.Equals(tag, current, StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }
}
