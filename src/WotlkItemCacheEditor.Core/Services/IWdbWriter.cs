using WotlkItemCacheEditor.Core.Models;

namespace WotlkItemCacheEditor.Core.Services;

public interface IWdbWriter
{
    WdbWriteResult ApplyChanges(WdbDocument document, string? destinationPath = null);
}

