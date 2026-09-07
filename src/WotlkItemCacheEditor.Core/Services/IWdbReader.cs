using WotlkItemCacheEditor.Core.Models;

namespace WotlkItemCacheEditor.Core.Services;

public interface IWdbReader
{
    WdbDocument Read(string filePath);
}

