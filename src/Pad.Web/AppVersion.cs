namespace Pad.Web;

/// <summary>The running release, as shown on every page.</summary>
public static class AppVersion
{
    public static string Current => "";

    public static string Format(string informationalVersion) => informationalVersion;
}
