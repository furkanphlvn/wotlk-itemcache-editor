using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using WotlkItemCacheEditor.Core.Models;

namespace WotlkItemCacheEditor.Core.Services;

public sealed class WdbWriter(
    IBackupService backupService,
    IFileValidationService validationService) : IWdbWriter
{
    public WdbWriteResult ApplyChanges(WdbDocument document, string? destinationPath = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        string sourcePath = Path.GetFullPath(document.SourcePath);
        string destination = Path.GetFullPath(destinationPath ?? sourcePath);
        List<EditRecord> edits = BuildAndValidateEdits(document);
        try
        {
            VerifySource(document, edits);
        }
        catch (WdbWriteException)
        {
            throw;
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new WdbWriteException(WdbWriteErrorKind.AccessDenied, "Access to the source WDB was denied.", exception);
        }
        catch (IOException exception) when (IsSharingViolation(exception))
        {
            throw new WdbWriteException(WdbWriteErrorKind.FileLocked, "The source WDB is locked by another process.", exception);
        }
        catch (IOException exception)
        {
            throw new WdbWriteException(WdbWriteErrorKind.SourceChanged, "The source WDB could not be verified.", exception);
        }

        string backupPath;
        try
        {
            backupPath = backupService.CreateBackup(sourcePath);
            if (!PathsEqual(sourcePath, destination) && File.Exists(destination))
            {
                _ = backupService.CreateBackup(destination);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new WdbWriteException(WdbWriteErrorKind.BackupFailure, "Unable to create the required backup.", exception);
        }

        string destinationDirectory = Path.GetDirectoryName(destination)!;
        Directory.CreateDirectory(destinationDirectory);
        string temporaryPath = Path.Combine(
            destinationDirectory,
            $"{Path.GetFileNameWithoutExtension(destination)}.tmp");

        try
        {
            File.Copy(sourcePath, temporaryPath, overwrite: true);
            PatchTemporaryFile(temporaryPath, edits, document.FileLength);
            int changedByteCount = validationService.ValidateOutput(sourcePath, temporaryPath, document, edits);
            ReplaceDestination(temporaryPath, destination);
            return new WdbWriteResult(destination, backupPath, edits.Count, changedByteCount);
        }
        catch (WdbWriteException)
        {
            throw;
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new WdbWriteException(WdbWriteErrorKind.AccessDenied, "Access was denied while writing the WDB.", exception);
        }
        catch (IOException exception) when (IsSharingViolation(exception))
        {
            throw new WdbWriteException(WdbWriteErrorKind.FileLocked, "The WDB is locked by another process.", exception);
        }
        catch (IOException exception)
        {
            throw new WdbWriteException(WdbWriteErrorKind.WriteFailure, "Unable to write the WDB.", exception);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }

    private static List<EditRecord> BuildAndValidateEdits(WdbDocument document)
    {
        List<EditRecord> edits = document.Items
            .Where(item => item.IsModified)
            .Select(item => new EditRecord(
                item.OriginalItemId,
                item.ItemId,
                item.OriginalName,
                item.Name,
                item.OriginalNameByteLength,
                item.OriginalDisplayId,
                item.DisplayId,
                item.RecordOffset,
                item.NameOffset,
                item.DisplayIdOffset))
            .ToList();

        if (edits.Count == 0)
        {
            throw new WdbWriteException(WdbWriteErrorKind.NoChanges, "There are no pending changes.");
        }

        if (document.Items.Any(item => !item.IsValid))
        {
            throw new WdbWriteException(WdbWriteErrorKind.InvalidEdit, "One or more edited records are invalid.");
        }

        uint? duplicate = document.Items
            .GroupBy(item => item.ItemId)
            .Where(group => group.Count() > 1)
            .Select(group => (uint?)group.Key)
            .FirstOrDefault();
        if (duplicate.HasValue)
        {
            throw new WdbWriteException(WdbWriteErrorKind.InvalidEdit, $"ItemID {duplicate.Value} is duplicated.");
        }

        return edits;
    }

    private static void VerifySource(WdbDocument document, IReadOnlyList<EditRecord> edits)
    {
        using FileStream stream = new(
            document.SourcePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            FileOptions.RandomAccess);

        if (stream.Length != document.FileLength)
        {
            throw new WdbWriteException(WdbWriteErrorKind.SourceChanged, "The source file length changed after it was opened.");
        }

        byte[] currentHash = SHA256.HashData(stream);
        if (!currentHash.AsSpan().SequenceEqual(document.SourceSha256.Span))
        {
            throw new WdbWriteException(WdbWriteErrorKind.SourceChanged, "The source file changed after it was opened.");
        }

        Span<byte> uintBytes = stackalloc byte[sizeof(uint)];
        foreach (EditRecord edit in edits)
        {
            VerifyRange(stream.Length, edit.RecordOffset, sizeof(uint));
            VerifyRange(stream.Length, edit.NameOffset, edit.NameByteLength);
            VerifyRange(stream.Length, edit.DisplayIdOffset, sizeof(uint));

            stream.Position = edit.RecordOffset;
            stream.ReadExactly(uintBytes);
            if (BinaryPrimitives.ReadUInt32LittleEndian(uintBytes) != edit.OriginalItemId)
            {
                throw new WdbWriteException(WdbWriteErrorKind.SourceChanged, $"ItemID verification failed at offset {edit.RecordOffset}.");
            }

            byte[] expectedName = Encoding.UTF8.GetBytes(edit.OriginalName);
            byte[] actualName = new byte[edit.NameByteLength];
            stream.Position = edit.NameOffset;
            stream.ReadExactly(actualName);
            if (!actualName.AsSpan().SequenceEqual(expectedName))
            {
                throw new WdbWriteException(WdbWriteErrorKind.SourceChanged, $"Name verification failed for ItemID {edit.OriginalItemId}.");
            }

            stream.Position = edit.DisplayIdOffset;
            stream.ReadExactly(uintBytes);
            if (BinaryPrimitives.ReadUInt32LittleEndian(uintBytes) != edit.OriginalDisplayId)
            {
                throw new WdbWriteException(WdbWriteErrorKind.SourceChanged, $"DisplayID verification failed for ItemID {edit.OriginalItemId}.");
            }
        }
    }

    private static void PatchTemporaryFile(string path, IReadOnlyList<EditRecord> edits, long expectedLength)
    {
        using FileStream stream = new(
            path,
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None,
            bufferSize: 64 * 1024,
            FileOptions.RandomAccess | FileOptions.WriteThrough);

        if (stream.Length != expectedLength)
        {
            throw new WdbWriteException(WdbWriteErrorKind.ValidationFailure, "Temporary copy length is invalid before patching.");
        }

        Span<byte> uintBytes = stackalloc byte[sizeof(uint)];
        foreach (EditRecord edit in edits)
        {
            if (edit.ItemIdChanged)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(uintBytes, edit.NewItemId);
                stream.Position = edit.RecordOffset;
                stream.Write(uintBytes);
            }

            if (edit.NameChanged)
            {
                byte[] nameBytes = Encoding.UTF8.GetBytes(edit.NewName);
                if (nameBytes.Length != edit.NameByteLength)
                {
                    throw new WdbWriteException(WdbWriteErrorKind.InvalidEdit, "A name edit would change the record length.");
                }

                stream.Position = edit.NameOffset;
                stream.Write(nameBytes);
            }

            if (edit.DisplayIdChanged)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(uintBytes, edit.NewDisplayId);
                stream.Position = edit.DisplayIdOffset;
                stream.Write(uintBytes);
            }
        }

        stream.Flush(flushToDisk: true);
        if (stream.Length != expectedLength)
        {
            throw new WdbWriteException(WdbWriteErrorKind.ValidationFailure, "Temporary file length changed while patching.");
        }
    }

    private static void ReplaceDestination(string temporaryPath, string destination)
    {
        if (File.Exists(destination))
        {
            File.Move(temporaryPath, destination, overwrite: true);
        }
        else
        {
            File.Move(temporaryPath, destination);
        }
    }

    private static void VerifyRange(long fileLength, long offset, int length)
    {
        if (offset < 0 || length < 0 || offset > fileLength - length)
        {
            throw new WdbWriteException(WdbWriteErrorKind.InvalidEdit, $"Patch range {offset}..{offset + length} is outside the source file.");
        }
    }

    private static bool PathsEqual(string first, string second) =>
        string.Equals(Path.GetFullPath(first), Path.GetFullPath(second), StringComparison.OrdinalIgnoreCase);

    private static bool IsSharingViolation(IOException exception)
    {
        int errorCode = exception.HResult & 0xFFFF;
        return errorCode is 32 or 33;
    }
}
