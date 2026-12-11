using System.Text;
using JobTracker.Application.Import;

namespace JobTracker.UnitTests;

public class TextFileDecoderTests
{
    [Fact]
    public void Decode_Utf8Bom_RemovesByteOrderMark()
    {
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }
            .Concat(Encoding.UTF8.GetBytes("Empresa"))
            .ToArray();

        Assert.Equal("Empresa", TextFileDecoder.Decode(bytes));
    }

    [Fact]
    public void Decode_Utf16LittleEndianWithBom_ReadsText()
    {
        var bytes = Encoding.Unicode.GetPreamble()
            .Concat(Encoding.Unicode.GetBytes("Empresa"))
            .ToArray();

        Assert.Equal("Empresa", TextFileDecoder.Decode(bytes));
    }

    [Fact]
    public void Decode_Utf16BigEndianWithBom_ReadsText()
    {
        var bytes = Encoding.BigEndianUnicode.GetPreamble()
            .Concat(Encoding.BigEndianUnicode.GetBytes("Empresa"))
            .ToArray();

        Assert.Equal("Empresa", TextFileDecoder.Decode(bytes));
    }

    [Fact]
    public void Decode_Utf16WithoutBom_GuessesLittleEndian()
    {
        var bytes = Encoding.Unicode.GetBytes("Empresa");

        Assert.Equal("Empresa", TextFileDecoder.Decode(bytes));
    }

    [Fact]
    public void Decode_Windows1252Text_FallsBackToLatin1()
    {
        var bytes = new byte[] { (byte)'C', (byte)'a', (byte)'f', 0xE9 };

        Assert.Equal("Café", TextFileDecoder.Decode(bytes));
    }
}
