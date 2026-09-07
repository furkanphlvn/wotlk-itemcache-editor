namespace WotlkItemCacheEditor.Core.Models;

/// <summary>Header values preserved from the local WDB file.</summary>
public sealed record WdbHeader(
    string Signature,
    uint Build,
    string RawLocale,
    uint Unknown1,
    uint Unknown2,
    uint Unknown3)
{
    public const int SerializedSize = 24;
}

