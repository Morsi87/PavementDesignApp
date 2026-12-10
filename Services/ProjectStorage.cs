using System.IO;
using System.Text.Json;
using PavementDesignApp.Models;

namespace PavementDesignApp.Services;

public static class ProjectStorage
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static void Save(PavementProject project, string path)
    {
        string json = JsonSerializer.Serialize(project, Options);
        File.WriteAllText(path, json);
    }

    public static PavementProject Load(string path)
    {
        string json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<PavementProject>(json, Options) ?? throw new InvalidOperationException("Empty or invalid project file.");
    }
}