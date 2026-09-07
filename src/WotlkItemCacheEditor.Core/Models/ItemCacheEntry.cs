using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace WotlkItemCacheEditor.Core.Models;

public sealed class ItemCacheEntry : INotifyPropertyChanged, IDataErrorInfo
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private uint _itemId;
    private string _name;
    private uint _displayId;

    public ItemCacheEntry(
        WdbRecord record,
        string name,
        long nameOffset,
        int nameByteLength,
        uint originalDisplayId,
        long displayIdOffset,
        uint classValue,
        uint subclassValue,
        int unknownValue,
        uint qualityValue,
        uint inventoryTypeValue,
        uint itemLevelValue)
    {
        Record = record;
        OriginalItemId = record.ItemId;
        _itemId = record.ItemId;
        OriginalName = name;
        _name = name;
        NameOffset = nameOffset;
        OriginalNameByteLength = nameByteLength;
        OriginalDisplayId = originalDisplayId;
        _displayId = originalDisplayId;
        DisplayIdOffset = displayIdOffset;
        ClassValue = classValue;
        SubclassValue = subclassValue;
        UnknownValue = unknownValue;
        QualityValue = qualityValue;
        InventoryTypeValue = inventoryTypeValue;
        ItemLevelValue = itemLevelValue;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public WdbRecord Record { get; }

    public uint OriginalItemId { get; }

    public uint ItemId
    {
        get => _itemId;
        set => SetField(ref _itemId, value);
    }

    public string OriginalName { get; }

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value ?? string.Empty);
    }

    public long NameOffset { get; }

    public int OriginalNameByteLength { get; }

    public int CurrentNameByteLength
    {
        get
        {
            try
            {
                return StrictUtf8.GetByteCount(Name);
            }
            catch (EncoderFallbackException)
            {
                return -1;
            }
        }
    }

    public uint OriginalDisplayId { get; }

    public uint DisplayId
    {
        get => _displayId;
        set => SetField(ref _displayId, value);
    }

    public long RecordOffset => Record.Offset;

    public long DisplayIdOffset { get; }

    public uint ClassValue { get; }

    public uint SubclassValue { get; }

    public int UnknownValue { get; }

    public uint QualityValue { get; }

    public uint InventoryTypeValue { get; }

    public uint ItemLevelValue { get; }

    public uint RecordLength => Record.PayloadLength;

    public bool IsModified =>
        ItemId != OriginalItemId ||
        !string.Equals(Name, OriginalName, StringComparison.Ordinal) ||
        DisplayId != OriginalDisplayId;

    public bool IsValid => string.IsNullOrEmpty(Error);

    public string Error
    {
        get
        {
            if (ItemId == 0)
            {
                return "ItemID must be greater than zero.";
            }

            string nameError = GetNameError();
            if (!string.IsNullOrEmpty(nameError))
            {
                return nameError;
            }

            return string.Empty;
        }
    }

    public string this[string columnName] => columnName switch
    {
        nameof(ItemId) when ItemId == 0 => "ItemID must be greater than zero.",
        nameof(Name) => GetNameError(),
        _ => string.Empty
    };

    public void RestoreOriginal()
    {
        ItemId = OriginalItemId;
        Name = OriginalName;
        DisplayId = OriginalDisplayId;
    }

    public void RestoreOriginalDisplayId() => DisplayId = OriginalDisplayId;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        OnPropertyChanged(propertyName);
        OnPropertyChanged(nameof(IsModified));
        OnPropertyChanged(nameof(IsValid));
        OnPropertyChanged(nameof(Error));
        if (string.Equals(propertyName, nameof(Name), StringComparison.Ordinal))
        {
            OnPropertyChanged(nameof(CurrentNameByteLength));
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private string GetNameError()
    {
        if (Name.Contains('\0', StringComparison.Ordinal))
        {
            return "Name cannot contain a NUL character.";
        }

        try
        {
            return StrictUtf8.GetByteCount(Name) == OriginalNameByteLength
                ? string.Empty
                : $"Name must remain exactly {OriginalNameByteLength} UTF-8 bytes to preserve the record layout.";
        }
        catch (EncoderFallbackException)
        {
            return "Name contains invalid Unicode text.";
        }
    }
}
