using System.Buffers.Binary;
using WotlkItemCacheEditor.Core.Models;
using WotlkItemCacheEditor.Core.Services;
using WotlkItemCacheEditor.SelfTests;

List<(string Name, Action Body)> tests =
[
    ("Header parsing", HeaderParsing),
    ("Record parsing and lookup", RecordParsingAndLookup),
    ("DisplayID offset", DisplayIdOffset),
    ("Little-endian conversion", LittleEndianConversion),
    ("Unsupported signature", UnsupportedSignature),
    ("Truncated record", TruncatedRecord),
    ("Impossible record length", ImpossibleRecordLength),
    ("DisplayID write and binary diff", DisplayIdWriteAndBinaryDiff),
    ("ItemID and equal-length name write", ItemIdAndEqualLengthNameWrite),
    ("Reject resized name", RejectResizedName),
    ("Reject embedded NUL name", RejectEmbeddedNullName),
    ("Reject duplicate ItemID", RejectDuplicateItemId),
    ("Reject changed source", RejectChangedSource),
    ("Reject out-of-range patch", RejectOutOfRangePatch),
    ("Search name, ItemID, and DisplayID", SearchFields),
    ("Local acceptance anchors", LocalAcceptanceAnchors)
];

int passed = 0;
int failed = 0;
int skipped = 0;

foreach ((string name, Action body) in tests)
{
    try
    {
        body();
        passed++;
        Console.WriteLine($"PASS  {name}");
    }
    catch (TestSkippedException exception)
    {
        skipped++;
        Console.WriteLine($"SKIP  {name}: {exception.Message}");
    }
    catch (Exception exception)
    {
        failed++;
        Console.WriteLine($"FAIL  {name}: {exception.Message}");
    }
}

Console.WriteLine();
Console.WriteLine($"Result: {passed} passed, {failed} failed, {skipped} skipped");
return failed == 0 ? 0 : 1;

static void HeaderParsing()
{
    using TestFile file = TestFile.FromBytes(SyntheticWdbBuilder.Create((100U, "Test Helm", 500U)));
    WdbDocument document = new WdbReader().Read(file.Path);
    TestAssert.Equal("BDIW", document.Header.Signature);
    TestAssert.Equal(12340U, document.Header.Build);
    TestAssert.Equal("SUne", document.Header.RawLocale);
    TestAssert.Equal(516U, document.Header.Unknown1);
    TestAssert.Equal(5U, document.Header.Unknown2);
    TestAssert.Equal(200U, document.Header.Unknown3);
}

static void RecordParsingAndLookup()
{
    byte[] bytes = SyntheticWdbBuilder.Create(
        (48402U, "Relentless Gladiator's Sunderer", 60850U),
        (22691U, "Corrupted Ashbringer", 35097U));
    using TestFile file = TestFile.FromBytes(bytes);
    WdbDocument document = new WdbReader().Read(file.Path);
    TestAssert.Equal(2, document.Items.Count);
    ItemCacheEntry item = document.Items.Single(candidate => candidate.ItemId == 48402);
    TestAssert.Equal("Relentless Gladiator's Sunderer", item.Name);
    TestAssert.Equal(60850U, item.DisplayId);
    TestAssert.Equal(document.FileLength - 8, document.TerminatorOffset);
}

static void DisplayIdOffset()
{
    byte[] bytes = SyntheticWdbBuilder.Create((22691U, "Corrupted Ashbringer", 35097U));
    using TestFile file = TestFile.FromBytes(bytes);
    ItemCacheEntry item = new WdbReader().Read(file.Path).Items.Single();
    TestAssert.Equal(24L + 24L + "Corrupted Ashbringer".Length, item.DisplayIdOffset);
    TestAssert.Equal(35097U, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan((int)item.DisplayIdOffset, 4)));
}

static void LittleEndianConversion()
{
    Span<byte> bytes = stackalloc byte[4];
    BinaryPrimitives.WriteUInt32LittleEndian(bytes, 35097U);
    TestAssert.True(bytes.SequenceEqual(new byte[] { 0x19, 0x89, 0x00, 0x00 }));
}

static void UnsupportedSignature()
{
    byte[] bytes = SyntheticWdbBuilder.Create((1U, "Item", 2U));
    bytes[0] = (byte)'X';
    using TestFile file = TestFile.FromBytes(bytes);
    WdbException exception = TestAssert.Throws<WdbException>(() => new WdbReader().Read(file.Path));
    TestAssert.Equal(WdbErrorKind.UnsupportedSignature, exception.Kind);
}

static void TruncatedRecord()
{
    byte[] valid = SyntheticWdbBuilder.Create((1U, "Item", 2U));
    byte[] truncated = valid[..^20];
    using TestFile file = TestFile.FromBytes(truncated);
    WdbException exception = TestAssert.Throws<WdbException>(() => new WdbReader().Read(file.Path));
    TestAssert.Equal(WdbErrorKind.Truncated, exception.Kind);
}

static void ImpossibleRecordLength()
{
    byte[] bytes = SyntheticWdbBuilder.Create((1U, "Item", 2U));
    BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(28, 4), uint.MaxValue);
    using TestFile file = TestFile.FromBytes(bytes);
    WdbException exception = TestAssert.Throws<WdbException>(() => new WdbReader().Read(file.Path));
    TestAssert.Equal(WdbErrorKind.Truncated, exception.Kind);
}

static void DisplayIdWriteAndBinaryDiff()
{
    byte[] original = SyntheticWdbBuilder.Create((48402U, "Relentless Gladiator's Sunderer", 60850U));
    using TestFile file = TestFile.FromBytes(original);
    WdbReader reader = new();
    WdbDocument document = reader.Read(file.Path);
    ItemCacheEntry item = document.Items.Single();
    item.DisplayId = 35097U;
    WdbWriter writer = CreateWriter(reader);
    WdbWriteResult result = writer.ApplyChanges(document);
    byte[] modified = File.ReadAllBytes(file.Path);
    IReadOnlyList<int> differences = BinaryDiff.FindDifferences(original, modified);

    TestAssert.Equal(original.Length, modified.Length);
    TestAssert.True(differences.Count > 0);
    TestAssert.True(differences.All(offset => offset >= item.DisplayIdOffset && offset < item.DisplayIdOffset + 4));
    TestAssert.Equal(differences.Count, result.ChangedByteCount);
    TestAssert.True(File.Exists(result.BackupPath));
    ItemCacheEntry reparsed = reader.Read(file.Path).Items.Single();
    TestAssert.Equal(48402U, reparsed.ItemId);
    TestAssert.Equal("Relentless Gladiator's Sunderer", reparsed.Name);
    TestAssert.Equal(35097U, reparsed.DisplayId);
}

static void ItemIdAndEqualLengthNameWrite()
{
    using TestFile file = TestFile.FromBytes(SyntheticWdbBuilder.Create((100U, "Test Helm", 500U)));
    WdbReader reader = new();
    WdbDocument document = reader.Read(file.Path);
    ItemCacheEntry item = document.Items.Single();
    item.ItemId = 101U;
    item.Name = "Best Helm";
    TestAssert.True(item.IsValid);
    _ = CreateWriter(reader).ApplyChanges(document);
    ItemCacheEntry reparsed = reader.Read(file.Path).Items.Single();
    TestAssert.Equal(101U, reparsed.ItemId);
    TestAssert.Equal("Best Helm", reparsed.Name);
    TestAssert.Equal(500U, reparsed.DisplayId);
}

static void RejectResizedName()
{
    using TestFile file = TestFile.FromBytes(SyntheticWdbBuilder.Create((100U, "Test Helm", 500U)));
    WdbReader reader = new();
    WdbDocument document = reader.Read(file.Path);
    document.Items.Single().Name = "A much longer helm";
    TestAssert.True(!document.Items.Single().IsValid);
    WdbWriteException exception = TestAssert.Throws<WdbWriteException>(() => CreateWriter(reader).ApplyChanges(document));
    TestAssert.Equal(WdbWriteErrorKind.InvalidEdit, exception.Kind);
}

static void RejectEmbeddedNullName()
{
    using TestFile file = TestFile.FromBytes(SyntheticWdbBuilder.Create((100U, "Test Helm", 500U)));
    WdbReader reader = new();
    WdbDocument document = reader.Read(file.Path);
    document.Items.Single().Name = "Test\0Helm";
    TestAssert.True(!document.Items.Single().IsValid);
    WdbWriteException exception = TestAssert.Throws<WdbWriteException>(() => CreateWriter(reader).ApplyChanges(document));
    TestAssert.Equal(WdbWriteErrorKind.InvalidEdit, exception.Kind);
}

static void RejectDuplicateItemId()
{
    using TestFile file = TestFile.FromBytes(SyntheticWdbBuilder.Create(
        (100U, "Test Helm", 500U),
        (101U, "Test Ring", 501U)));
    WdbReader reader = new();
    WdbDocument document = reader.Read(file.Path);
    document.Items[1].ItemId = 100U;
    WdbWriteException exception = TestAssert.Throws<WdbWriteException>(() => CreateWriter(reader).ApplyChanges(document));
    TestAssert.Equal(WdbWriteErrorKind.InvalidEdit, exception.Kind);
}

static void RejectChangedSource()
{
    using TestFile file = TestFile.FromBytes(SyntheticWdbBuilder.Create((100U, "Test Helm", 500U)));
    WdbReader reader = new();
    WdbDocument document = reader.Read(file.Path);
    document.Items.Single().DisplayId = 501U;
    using (FileStream stream = new(file.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
    {
        stream.Position = document.Items.Single().DisplayIdOffset + 10;
        int current = stream.ReadByte();
        stream.Position--;
        stream.WriteByte((byte)(current ^ 0x01));
    }

    WdbWriteException exception = TestAssert.Throws<WdbWriteException>(() => CreateWriter(reader).ApplyChanges(document));
    TestAssert.Equal(WdbWriteErrorKind.SourceChanged, exception.Kind);
}

static void RejectOutOfRangePatch()
{
    using TestFile file = TestFile.FromBytes(SyntheticWdbBuilder.Create((100U, "Test Helm", 500U)));
    WdbReader reader = new();
    WdbDocument parsed = reader.Read(file.Path);
    ItemCacheEntry original = parsed.Items.Single();
    WdbRecord invalidRecord = new(0, original.ItemId, parsed.FileLength - 2, original.RecordLength);
    ItemCacheEntry invalidItem = new(
        invalidRecord,
        original.Name,
        original.NameOffset,
        original.OriginalNameByteLength,
        original.OriginalDisplayId,
        original.DisplayIdOffset,
        original.ClassValue,
        original.SubclassValue,
        original.UnknownValue,
        original.QualityValue,
        original.InventoryTypeValue,
        original.ItemLevelValue);
    invalidItem.DisplayId = 501U;
    WdbDocument invalidDocument = new(
        parsed.SourcePath,
        parsed.FileLength,
        parsed.LastWriteTimeUtc,
        parsed.Header,
        [invalidRecord],
        [invalidItem],
        parsed.TerminatorOffset,
        parsed.SourceSha256.ToArray());

    WdbWriteException exception = TestAssert.Throws<WdbWriteException>(() => CreateWriter(reader).ApplyChanges(invalidDocument));
    TestAssert.Equal(WdbWriteErrorKind.InvalidEdit, exception.Kind);
}

static void SearchFields()
{
    using TestFile file = TestFile.FromBytes(SyntheticWdbBuilder.Create(
        (48402U, "Relentless Gladiator's Sunderer", 60850U),
        (22691U, "Corrupted Ashbringer", 35097U)));
    WdbDocument document = new WdbReader().Read(file.Path);
    ItemSearchService search = new();
    TestAssert.Equal(1, document.Items.Count(item => search.Matches(item, "relentless")));
    TestAssert.Equal(1, document.Items.Count(item => search.Matches(item, "22691")));
    TestAssert.Equal(1, document.Items.Count(item => search.Matches(item, "35097")));
    TestAssert.Equal(2, document.Items.Count(item => search.Matches(item, string.Empty)));
}

static void LocalAcceptanceAnchors()
{
    string? repositoryRoot = FindRepositoryRoot();
    if (repositoryRoot is null)
    {
        throw new TestSkippedException("Repository root could not be located.");
    }

    string samplePath = Path.Combine(repositoryRoot, "samples", "itemcache.wdb");
    if (!File.Exists(samplePath))
    {
        throw new TestSkippedException("samples/itemcache.wdb is not present.");
    }

    WdbDocument document = new WdbReader().Read(samplePath);
    AssertItem(document, 22691U, "Corrupted Ashbringer", 35097U);
    AssertItem(document, 47069U, "Justicebringer", 60580U);
    ItemCacheEntry sunderer = document.Items.Single(candidate => candidate.ItemId == 48402U);
    TestAssert.Equal("Relentless Gladiator's Sunderer", sunderer.Name);
    TestAssert.True(
        sunderer.DisplayId is 60850U or 35097U,
        $"ItemID 48402 has unexpected DisplayID {sunderer.DisplayId}; expected the stated original or already-edited value.");
}

static void AssertItem(WdbDocument document, uint itemId, string name, uint displayId)
{
    ItemCacheEntry item = document.Items.Single(candidate => candidate.ItemId == itemId);
    TestAssert.Equal(name, item.Name, $"ItemID {itemId} name mismatch.");
    TestAssert.Equal(displayId, item.DisplayId, $"ItemID {itemId} DisplayID mismatch.");
}

static string? FindRepositoryRoot()
{
    foreach (string startPath in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
    {
        DirectoryInfo? directory = new(startPath);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "WotlkItemCacheEditor.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }
    }

    return null;
}

static WdbWriter CreateWriter(IWdbReader reader) =>
    new(new BackupService(), new FileValidationService(reader));

internal sealed class TestFile : IDisposable
{
    private TestFile(string path)
    {
        Path = path;
    }

    public string Path { get; }

    public static TestFile FromBytes(byte[] bytes)
    {
        string root = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "WotlkItemCacheEditor.SelfTests");
        Directory.CreateDirectory(root);
        string path = System.IO.Path.Combine(root, $"{Guid.NewGuid():N}.wdb");
        File.WriteAllBytes(path, bytes);
        return new TestFile(path);
    }

    public void Dispose()
    {
        if (File.Exists(Path))
        {
            File.Delete(Path);
        }

        string directory = System.IO.Path.GetDirectoryName(Path)!;
        string backupDirectory = System.IO.Path.Combine(directory, "Backups");
        if (Directory.Exists(backupDirectory))
        {
            foreach (string backup in Directory.EnumerateFiles(backupDirectory, "*.wdb", SearchOption.TopDirectoryOnly))
            {
                File.Delete(backup);
            }

            Directory.Delete(backupDirectory, recursive: false);
        }
    }
}
