using WotlkItemCacheEditor.Core.Models;
using WotlkItemCacheEditor.Core.Services;

string path = args.Length > 0
    ? args[0]
    : Path.Combine("samples", "itemcache.wdb");

try
{
    WdbDocument document = new WdbReader().Read(path);
    Console.WriteLine($"File:       {document.SourcePath}");
    Console.WriteLine($"Size:       {document.FileLength:N0} bytes");
    Console.WriteLine($"Signature:  {document.Header.Signature}");
    Console.WriteLine($"Build:      {document.Header.Build}");
    Console.WriteLine($"Raw locale: {document.Header.RawLocale}");
    Console.WriteLine($"Unknowns:   {document.Header.Unknown1}, {document.Header.Unknown2}, {document.Header.Unknown3}");
    Console.WriteLine($"Records:    {document.Items.Count:N0}");
    Console.WriteLine($"Terminator: {document.TerminatorOffset:N0}");
    Console.WriteLine();

    foreach (uint itemId in new uint[] { 48402, 22691, 47069 })
    {
        ItemCacheEntry? item = document.Items.FirstOrDefault(candidate => candidate.ItemId == itemId);
        Console.WriteLine(item is null
            ? $"{itemId}: not present"
            : $"{item.ItemId}: {item.Name} | DisplayID {item.DisplayId} | record {item.RecordOffset} | display {item.DisplayIdOffset}");
    }

    return 0;
}
catch (WdbException exception)
{
    Console.Error.WriteLine($"{exception.Kind}: {exception.Message}");
    return 2;
}

