using WotlkItemCacheEditor.Core.Models;

namespace WotlkItemCacheEditor.Core.Services;

public sealed class FileValidationService(IWdbReader reader) : IFileValidationService
{
    public int ValidateOutput(
        string sourcePath,
        string outputPath,
        WdbDocument sourceDocument,
        IReadOnlyList<EditRecord> edits)
    {
        FileInfo sourceInfo = new(sourcePath);
        FileInfo outputInfo = new(outputPath);
        if (sourceInfo.Length != outputInfo.Length || outputInfo.Length != sourceDocument.FileLength)
        {
            throw new WdbWriteException(
                WdbWriteErrorKind.ValidationFailure,
                "The temporary output length differs from the source.");
        }

        WdbDocument output = reader.Read(outputPath);
        if (output.Items.Count != sourceDocument.Items.Count)
        {
            throw new WdbWriteException(
                WdbWriteErrorKind.ValidationFailure,
                $"Record count changed from {sourceDocument.Items.Count} to {output.Items.Count}.");
        }

        foreach (EditRecord edit in edits)
        {
            ItemCacheEntry? item = output.Items.FirstOrDefault(candidate => candidate.ItemId == edit.NewItemId);
            if (item is null ||
                !string.Equals(item.Name, edit.NewName, StringComparison.Ordinal) ||
                item.DisplayId != edit.NewDisplayId)
            {
                throw new WdbWriteException(
                    WdbWriteErrorKind.ValidationFailure,
                    $"Edited record for original ItemID {edit.OriginalItemId} did not reparse with the expected values.");
            }
        }

        List<(long Start, long End)> allowedRanges = BuildAllowedRanges(edits);
        int differenceCount = ValidateDifferences(sourcePath, outputPath, allowedRanges);
        return differenceCount;
    }

    private static List<(long Start, long End)> BuildAllowedRanges(IReadOnlyList<EditRecord> edits)
    {
        List<(long Start, long End)> ranges = [];
        foreach (EditRecord edit in edits)
        {
            if (edit.ItemIdChanged)
            {
                ranges.Add((edit.RecordOffset, edit.RecordOffset + sizeof(uint)));
            }

            if (edit.NameChanged)
            {
                ranges.Add((edit.NameOffset, edit.NameOffset + edit.NameByteLength));
            }

            if (edit.DisplayIdChanged)
            {
                ranges.Add((edit.DisplayIdOffset, edit.DisplayIdOffset + sizeof(uint)));
            }
        }

        return ranges;
    }

    private static int ValidateDifferences(
        string sourcePath,
        string outputPath,
        IReadOnlyList<(long Start, long End)> allowedRanges)
    {
        using FileStream source = File.OpenRead(sourcePath);
        using FileStream output = File.OpenRead(outputPath);
        byte[] sourceBuffer = new byte[64 * 1024];
        byte[] outputBuffer = new byte[64 * 1024];
        long absoluteOffset = 0;
        int differenceCount = 0;

        while (true)
        {
            int sourceRead = source.Read(sourceBuffer);
            int outputRead = output.Read(outputBuffer);
            if (sourceRead != outputRead)
            {
                throw new WdbWriteException(WdbWriteErrorKind.ValidationFailure, "File lengths changed during binary diff.");
            }

            if (sourceRead == 0)
            {
                break;
            }

            for (int index = 0; index < sourceRead; index++)
            {
                if (sourceBuffer[index] == outputBuffer[index])
                {
                    continue;
                }

                long position = absoluteOffset + index;
                if (!allowedRanges.Any(range => position >= range.Start && position < range.End))
                {
                    throw new WdbWriteException(
                        WdbWriteErrorKind.ValidationFailure,
                        $"Unexpected binary difference at offset {position}.");
                }

                differenceCount++;
            }

            absoluteOffset += sourceRead;
        }

        return differenceCount;
    }
}

