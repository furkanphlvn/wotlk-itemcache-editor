using WotlkItemCacheEditor.Core.Models;

namespace WotlkItemCacheEditor.Core.Services;

public interface IFileValidationService
{
    int ValidateOutput(
        string sourcePath,
        string outputPath,
        WdbDocument sourceDocument,
        IReadOnlyList<EditRecord> edits);
}

