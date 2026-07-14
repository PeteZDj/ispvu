namespace Ispvu.Agent;

internal static class LocalPaths
{
    public static string DataDirectory
    {
        get
        {
            var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var path = Path.Combine(root, "ISPvu");
            Directory.CreateDirectory(path);
            return path;
        }
    }

    public static string DatabaseFile => Path.Combine(DataDirectory, "ispvu.db");
    public static string TokenFile => Path.Combine(DataDirectory, "agent.token");
}

