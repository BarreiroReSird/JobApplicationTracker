using System.Buffers.Binary;
using System.Text;

namespace JobTracker.Application.Import;

public static class BsonCodec
{
    private const byte TypeDouble = 0x01;
    private const byte TypeString = 0x02;
    private const byte TypeDocument = 0x03;
    private const byte TypeArray = 0x04;
    private const byte TypeBinary = 0x05;
    private const byte TypeBoolean = 0x08;
    private const byte TypeDateTime = 0x09;
    private const byte TypeNull = 0x0A;
    private const byte TypeInt32 = 0x10;
    private const byte TypeInt64 = 0x12;

    public static List<Dictionary<string, object?>> ReadDocuments(Stream stream)
    {
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var data = memory.ToArray();
        var documents = new List<Dictionary<string, object?>>();
        var position = 0;

        while (position + 4 <= data.Length)
        {
            var length = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position));
            if (length < 5 || position + length > data.Length)
            {
                break;
            }

            var reader = new Reader(data, position);
            documents.Add(ReadDocument(reader));
            position = reader.Position;
        }

        return documents;
    }

    public static void WriteDocument(Stream stream, IReadOnlyDictionary<string, string?> fields)
    {
        var body = new List<byte>();
        foreach (var (name, value) in fields)
        {
            body.Add(TypeString);
            WriteCString(body, name);
            WriteStringValue(body, value ?? string.Empty);
        }

        body.Add(0x00);
        Span<byte> header = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, 4 + body.Count);
        stream.Write(header);
        stream.Write(body.ToArray());
    }

    private static Dictionary<string, object?> ReadDocument(Reader reader)
    {
        var end = ReadContainerEnd(reader);
        var document = new Dictionary<string, object?>();

        while (reader.Position < end - 1 && reader.Data[reader.Position] != 0x00)
        {
            var type = reader.Data[reader.Position++];
            var name = reader.ReadCString();
            document[name] = ReadValue(reader, type);
        }

        reader.Position = end;
        return document;
    }

    private static List<object?> ReadArray(Reader reader)
    {
        var end = ReadContainerEnd(reader);
        var items = new List<object?>();

        while (reader.Position < end - 1 && reader.Data[reader.Position] != 0x00)
        {
            var type = reader.Data[reader.Position++];
            _ = reader.ReadCString();
            items.Add(ReadValue(reader, type));
        }

        reader.Position = end;
        return items;
    }

    private static int ReadContainerEnd(Reader reader)
    {
        var length = reader.ReadInt32();
        return reader.Position + length - 4;
    }

    private static object? ReadValue(Reader reader, byte type)
    {
        switch (type)
        {
            case TypeDouble:
                return reader.ReadDouble();
            case TypeString:
                return reader.ReadString();
            case TypeDocument:
                return ReadDocument(reader);
            case TypeArray:
                return ReadArray(reader);
            case TypeBinary:
                return reader.ReadBinary();
            case TypeBoolean:
                return reader.ReadBoolean();
            case TypeDateTime:
                return DateTimeOffset.FromUnixTimeMilliseconds(reader.ReadInt64());
            case TypeNull:
                return null;
            case TypeInt32:
                return reader.ReadInt32();
            case TypeInt64:
                return reader.ReadInt64();
            default:
                throw new InvalidDataException($"Unsupported BSON type: 0x{type:X2}");
        }
    }

    private static void WriteCString(List<byte> buffer, string value)
    {
        buffer.AddRange(Encoding.UTF8.GetBytes(value));
        buffer.Add(0x00);
    }

    private static void WriteStringValue(List<byte> buffer, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(length, bytes.Length + 1);
        buffer.AddRange(length.ToArray());
        buffer.AddRange(bytes);
        buffer.Add(0x00);
    }

    private sealed class Reader
    {
        public Reader(byte[] data, int position)
        {
            Data = data;
            Position = position;
        }

        public byte[] Data { get; }
        public int Position { get; set; }

        public int ReadInt32()
        {
            var value = BinaryPrimitives.ReadInt32LittleEndian(Data.AsSpan(Position));
            Position += 4;
            return value;
        }

        public long ReadInt64()
        {
            var value = BinaryPrimitives.ReadInt64LittleEndian(Data.AsSpan(Position));
            Position += 8;
            return value;
        }

        public double ReadDouble()
        {
            var value = BinaryPrimitives.ReadDoubleLittleEndian(Data.AsSpan(Position));
            Position += 8;
            return value;
        }

        public bool ReadBoolean()
        {
            return Data[Position++] != 0;
        }

        public string ReadCString()
        {
            var start = Position;
            while (Position < Data.Length && Data[Position] != 0x00)
            {
                Position++;
            }

            var text = Encoding.UTF8.GetString(Data, start, Position - start);
            Position++;
            return text;
        }

        public string ReadString()
        {
            var length = ReadInt32();
            var text = Encoding.UTF8.GetString(Data, Position, length - 1);
            Position += length;
            return text;
        }

        public byte[] ReadBinary()
        {
            var length = ReadInt32();
            _ = Data[Position++];
            var bytes = Data.AsSpan(Position, length).ToArray();
            Position += length;
            return bytes;
        }
    }
}
