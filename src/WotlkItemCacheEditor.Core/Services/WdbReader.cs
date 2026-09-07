using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using WotlkItemCacheEditor.Core.Models;

namespace WotlkItemCacheEditor.Core.Services;

public sealed class WdbReader : IWdbReader
{
    private const string SupportedSignature = "BDIW";
    private const uint SupportedBuild = 12340;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public WdbDocument Read(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        string fullPath = Path.GetFullPath(filePath);

        try
        {
            return ReadCore(fullPath);
        }
        catch (WdbException)
        {
            throw;
        }
        catch (DecoderFallbackException exception)
        {
            throw new WdbException(
                WdbErrorKind.InvalidText,
                "An item name is not valid UTF-8. This locale is not currently supported safely.",
                exception);
        }
        catch (EndOfStreamException exception)
        {
            throw new WdbException(
                WdbErrorKind.Truncated,
                "The WDB ends before the declared structure is complete.",
                exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new WdbException(
                WdbErrorKind.AccessDenied,
                $"Access to '{fullPath}' was denied.",
                exception);
        }
        catch (IOException exception) when (IsSharingViolation(exception))
        {
            throw new WdbException(
                WdbErrorKind.FileLocked,
                $"'{fullPath}' is locked by another process.",
                exception);
        }
        catch (IOException exception)
        {
            throw new WdbException(
                WdbErrorKind.IoFailure,
                $"Unable to read '{fullPath}'.",
                exception);
        }
        catch (OverflowException exception)
        {
            throw new WdbException(
                WdbErrorKind.Malformed,
                "A WDB offset or record length overflowed its valid range.",
                exception);
        }
    }

    private static WdbDocument ReadCore(string fullPath)
    {
        FileInfo initialInfo = new(fullPath);
        DateTime initialLastWriteTimeUtc = initialInfo.LastWriteTimeUtc;

        using FileStream stream = new(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            FileOptions.SequentialScan);

        if (stream.Length < WdbHeader.SerializedSize + 8)
        {
            throw new WdbException(
                WdbErrorKind.Truncated,
                $"The file is {stream.Length} bytes; a supported WDB requires at least 32 bytes.");
        }

        using BinaryReader reader = new(stream, Encoding.UTF8, leaveOpen: true);
        WdbHeader header = ReadHeader(reader);
        List<WdbRecord> records = [];
        List<ItemCacheEntry> items = [];
        HashSet<uint> itemIds = [];
        long terminatorOffset = -1;

        while (stream.Position + 8 <= stream.Length)
        {
            long recordOffset = stream.Position;
            uint itemId = reader.ReadUInt32();
            uint payloadLength = reader.ReadUInt32();

            if (itemId == 0 && payloadLength == 0)
            {
                terminatorOffset = recordOffset;
                ValidateZeroTail(reader);
                break;
            }

            if (itemId == 0 || payloadLength == 0)
            {
                throw MalformedRecord(records.Count, recordOffset, itemId, "zero ItemID or payload length");
            }

            if (!itemIds.Add(itemId))
            {
                throw new WdbException(
                    WdbErrorKind.DuplicateItemId,
                    $"ItemID {itemId} occurs more than once (record {records.Count}, offset {recordOffset}).");
            }

            long payloadOffset = stream.Position;
            long payloadEnd = checked(payloadOffset + payloadLength);
            if (payloadEnd > stream.Length)
            {
                throw new WdbException(
                    WdbErrorKind.Truncated,
                    $"Record {records.Count} (ItemID {itemId}) declares an end at {payloadEnd}, beyond file length {stream.Length}.");
            }

            if (payloadLength < 20)
            {
                throw MalformedRecord(records.Count, recordOffset, itemId, "payload is too short for the confirmed fields");
            }

            uint classValue = reader.ReadUInt32();
            uint subclassValue = reader.ReadUInt32();
            int unknownValue = reader.ReadInt32();

            long nameOffset = stream.Position;
            string name = ReadNullTerminatedString(reader, payloadEnd, decode: true);
            int nameByteLength = checked((int)(stream.Position - nameOffset - 1));
            _ = ReadNullTerminatedString(reader, payloadEnd, decode: false);
            _ = ReadNullTerminatedString(reader, payloadEnd, decode: false);
            _ = ReadNullTerminatedString(reader, payloadEnd, decode: false);

            long displayIdOffset = stream.Position;
            if (displayIdOffset + sizeof(uint) > payloadEnd)
            {
                throw MalformedRecord(records.Count, recordOffset, itemId, "DisplayID falls outside the declared payload");
            }

            uint displayId = reader.ReadUInt32();
            if (displayIdOffset + 40 > payloadEnd)
            {
                throw MalformedRecord(records.Count, recordOffset, itemId, "confirmed early fields fall outside the declared payload");
            }

            uint qualityValue = reader.ReadUInt32();
            _ = reader.ReadUInt32();
            _ = reader.ReadUInt32();
            _ = reader.ReadUInt32();
            _ = reader.ReadUInt32();
            uint inventoryTypeValue = reader.ReadUInt32();
            _ = reader.ReadUInt32();
            _ = reader.ReadUInt32();
            uint itemLevelValue = reader.ReadUInt32();
            WdbRecord record = new(records.Count, itemId, recordOffset, payloadLength);
            records.Add(record);
            items.Add(new ItemCacheEntry(
                record,
                name,
                nameOffset,
                nameByteLength,
                displayId,
                displayIdOffset,
                classValue,
                subclassValue,
                unknownValue,
                qualityValue,
                inventoryTypeValue,
                itemLevelValue));
            stream.Position = payloadEnd;
        }

        if (terminatorOffset < 0)
        {
            throw new WdbException(WdbErrorKind.Truncated, "The WDB has no complete zero ItemID/length terminator.");
        }

        stream.Position = 0;
        byte[] sourceSha256 = SHA256.HashData(stream);
        FileInfo finalInfo = new(fullPath);
        if (finalInfo.Length != stream.Length || finalInfo.LastWriteTimeUtc != initialLastWriteTimeUtc)
        {
            throw new WdbException(WdbErrorKind.IoFailure, "The WDB changed while it was being parsed.");
        }

        return new WdbDocument(
            fullPath,
            stream.Length,
            initialLastWriteTimeUtc,
            header,
            records.AsReadOnly(),
            items.AsReadOnly(),
            terminatorOffset,
            sourceSha256);
    }

    private static WdbHeader ReadHeader(BinaryReader reader)
    {
        string signature = Encoding.ASCII.GetString(ReadExactly(reader, 4));
        if (!string.Equals(signature, SupportedSignature, StringComparison.Ordinal))
        {
            throw new WdbException(
                WdbErrorKind.UnsupportedSignature,
                $"Unsupported WDB signature '{ToPrintable(signature)}'; expected '{SupportedSignature}'.");
        }

        uint build = reader.ReadUInt32();
        if (build != SupportedBuild)
        {
            throw new WdbException(
                WdbErrorKind.UnsupportedBuild,
                $"Unsupported WDB build value {build}; only the locally validated value {SupportedBuild} is accepted.");
        }

        string rawLocale = Encoding.ASCII.GetString(ReadExactly(reader, 4));
        uint unknown1 = reader.ReadUInt32();
        uint unknown2 = reader.ReadUInt32();
        uint unknown3 = reader.ReadUInt32();
        return new WdbHeader(signature, build, rawLocale, unknown1, unknown2, unknown3);
    }

    private static string ReadNullTerminatedString(BinaryReader reader, long payloadEnd, bool decode)
    {
        ArrayBufferWriter<byte>? buffer = decode ? new ArrayBufferWriter<byte>(64) : null;

        while (reader.BaseStream.Position < payloadEnd)
        {
            byte value = reader.ReadByte();
            if (value == 0)
            {
                return buffer is null ? string.Empty : StrictUtf8.GetString(buffer.WrittenSpan);
            }

            if (buffer is not null)
            {
                Span<byte> destination = buffer.GetSpan(1);
                destination[0] = value;
                buffer.Advance(1);
            }
        }

        throw new WdbException(
            WdbErrorKind.Malformed,
            "A record string is not terminated before the declared payload boundary.");
    }

    private static void ValidateZeroTail(BinaryReader reader)
    {
        while (reader.BaseStream.Position < reader.BaseStream.Length)
        {
            if (reader.ReadByte() != 0)
            {
                throw new WdbException(
                    WdbErrorKind.Malformed,
                    "Non-zero data occurs after the WDB terminator.");
            }
        }
    }

    private static byte[] ReadExactly(BinaryReader reader, int count)
    {
        byte[] bytes = reader.ReadBytes(count);
        if (bytes.Length != count)
        {
            throw new EndOfStreamException();
        }

        return bytes;
    }

    private static WdbException MalformedRecord(int index, long offset, uint itemId, string reason) =>
        new(
            WdbErrorKind.Malformed,
            $"Record {index} (ItemID {itemId}) at offset {offset} is malformed: {reason}.");

    private static bool IsSharingViolation(IOException exception)
    {
        int errorCode = exception.HResult & 0xFFFF;
        return errorCode is 32 or 33;
    }

    private static string ToPrintable(string value) =>
        string.Concat(value.Select(character => char.IsControl(character) ? '?' : character));
}
