namespace WotlkItemCacheEditor.Core.Services;

public static class BinaryDiff
{
    public static IReadOnlyList<int> FindDifferences(ReadOnlySpan<byte> original, ReadOnlySpan<byte> modified)
    {
        if (original.Length != modified.Length)
        {
            throw new ArgumentException("Binary diff requires equal-length inputs.");
        }

        List<int> differences = [];
        for (int index = 0; index < original.Length; index++)
        {
            if (original[index] != modified[index])
            {
                differences.Add(index);
            }
        }

        return differences;
    }
}

