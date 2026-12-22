namespace Notchwick.Services;

public static class AppInfo
{
    public const string RepositoryUrl = "https://github.com/OguzhanYDogan/Notchwick";

    /// <summary>E.g. "1.0.0"; set by Version in Notchwick.csproj.</summary>
    public static string Version { get; } = typeof(AppInfo).Assembly.GetName().Version?.ToString(3) ?? "";
}
