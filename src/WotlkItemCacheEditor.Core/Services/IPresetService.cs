using WotlkItemCacheEditor.Core.Models;

namespace WotlkItemCacheEditor.Core.Services;

public interface IPresetService
{
    IReadOnlyList<AppearancePreset> LoadFromDirectory(string directoryPath);
}

