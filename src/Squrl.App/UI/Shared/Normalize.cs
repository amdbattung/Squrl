namespace Squrl.App.UI.Shared;

public static class Normalize
{
    public static string? String(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
    
    public static Guid? Guid(Guid? value)
    {
        return value == null || value == System.Guid.Empty ? null : value;
    }
}