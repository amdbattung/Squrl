namespace Squrl.App.UI.Shared;

public static class NormalizeString
{
    public static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}