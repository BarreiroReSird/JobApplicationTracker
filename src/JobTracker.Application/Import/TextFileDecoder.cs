using System.Text;

namespace JobTracker.Application.Import;

public static class TextFileDecoder
{
    public static string Decode(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        }

        if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0x00 && bytes[3] == 0x00)
        {
            return new UTF32Encoding(false, true).GetString(bytes, 4, bytes.Length - 4);
        }

        if (bytes.Length >= 4 && bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0xFE && bytes[3] == 0xFF)
        {
            return new UTF32Encoding(true, true).GetString(bytes, 4, bytes.Length - 4);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        }

        if (LooksLikeUtf16(bytes, littleEndian: true))
        {
            return Encoding.Unicode.GetString(bytes);
        }

        if (LooksLikeUtf16(bytes, littleEndian: false))
        {
            return Encoding.BigEndianUnicode.GetString(bytes);
        }

        try
        {
            return new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes);
        }
    }

    private static bool LooksLikeUtf16(byte[] bytes, bool littleEndian)
    {
        var sampleLength = Math.Min(bytes.Length, 400);
        if (sampleLength < 8)
        {
            return false;
        }

        var zeroAtEven = 0;
        var zeroAtOdd = 0;
        var pairs = 0;
        for (var i = 0; i + 1 < sampleLength; i += 2)
        {
            if (bytes[i] == 0x00) zeroAtEven++;
            if (bytes[i + 1] == 0x00) zeroAtOdd++;
            pairs++;
        }

        var dominant = littleEndian ? zeroAtOdd : zeroAtEven;
        var other = littleEndian ? zeroAtEven : zeroAtOdd;
        return dominant >= 4 && dominant > other * 4;
    }
}
