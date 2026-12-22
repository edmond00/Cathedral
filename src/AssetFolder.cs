namespace Cathedral;

/// <summary>Finds a folder of <c>assets/</c> whatever directory the game was launched from.</summary>
public static class AssetFolder
{
    /// <summary>The folder beside the executable, else the path as given (a run from the project root).</summary>
    public static string Resolve(string path)
    {
        var installed = Path.Combine(AppContext.BaseDirectory, path);
        return Directory.Exists(installed) ? installed : path;
    }
}
