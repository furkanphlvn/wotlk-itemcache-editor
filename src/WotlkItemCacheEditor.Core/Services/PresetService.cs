using System.Text.Json;
using WotlkItemCacheEditor.Core.Models;

namespace WotlkItemCacheEditor.Core.Services;

public sealed class PresetService : IPresetService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public IReadOnlyList<AppearancePreset> LoadFromDirectory(string directoryPath)
    {
        if (!Directory.Exists(directoryPath))
        {
            return [];
        }

        List<AppearancePreset> presets = [];
        foreach (string path in Directory.EnumerateFiles(directoryPath, "*.json", SearchOption.TopDirectoryOnly))
        {
            string json = File.ReadAllText(path);
            AppearancePreset? preset = JsonSerializer.Deserialize<AppearancePreset>(json, JsonOptions);
            if (preset is not null && !string.IsNullOrWhiteSpace(preset.Name))
            {
                presets.Add(preset);
            }
        }

        return presets.OrderBy(preset => preset.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
