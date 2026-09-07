using System.Text;

namespace WotlkItemCacheEditor.SelfTests;

internal static class SyntheticWdbBuilder
{
    public static byte[] Create(params (uint ItemId, string Name, uint DisplayId)[] items)
    {
        using MemoryStream output = new();
        using BinaryWriter writer = new(output, Encoding.UTF8, leaveOpen: true);
        writer.Write(Encoding.ASCII.GetBytes("BDIW"));
        writer.Write(12340U);
        writer.Write(Encoding.ASCII.GetBytes("SUne"));
        writer.Write(516U);
        writer.Write(5U);
        writer.Write(200U);

        foreach ((uint itemId, string name, uint displayId) in items)
        {
            byte[] payload = CreatePayload(name, displayId, itemId);
            writer.Write(itemId);
            writer.Write((uint)payload.Length);
            writer.Write(payload);
        }

        writer.Write(0U);
        writer.Write(0U);
        writer.Flush();
        return output.ToArray();
    }

    private static byte[] CreatePayload(string name, uint displayId, uint itemId)
    {
        using MemoryStream payload = new();
        using BinaryWriter writer = new(payload, Encoding.UTF8, leaveOpen: true);
        writer.Write(2U);
        writer.Write(1U);
        writer.Write(-1);
        writer.Write(Encoding.UTF8.GetBytes(name));
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write(displayId);
        writer.Write(new byte[397 + (int)(itemId % 7)]);
        writer.Flush();
        return payload.ToArray();
    }
}

