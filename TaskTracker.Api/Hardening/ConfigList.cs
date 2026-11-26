namespace TaskTracker.Api.Hardening;

/// <summary>
/// Reads a list-valued setting. Accepts an array (<c>Auth:ApiKeys:0</c>, <c>Auth:ApiKeys:1</c>, ...) and also a
/// single delimited string (<c>Auth__ApiKeys=a,b</c>), which is far easier to set as an environment variable.
/// </summary>
internal static class ConfigList
{
    private static readonly char[] Separators = [',', ';'];

    public static string[] Read(IConfiguration configuration, string key)
    {
        var section = configuration.GetSection(key);
        var values = new List<string>();

        if (section.Value is { } single) values.AddRange(single.Split(Separators));
        foreach (var child in section.GetChildren())
            if (child.Value is { } item) values.AddRange(item.Split(Separators));

        return values.Select(v => v.Trim()).Where(v => v.Length > 0).Distinct(StringComparer.Ordinal).ToArray();
    }
}
