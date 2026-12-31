using System.Buffers;
using System.Buffers.Text;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace AmbesaSql.Data.Reading;

/// <summary>
/// GetStream of a BLOB column: reads the base64 of the row from the raw UTF-8 of its JSON as it is
/// read, a part at a time, with its JSON escapes (+ for +), never a second copy of the value. Valid while the reader stays on that
/// row; after it moved, 24000.
/// </summary>
internal sealed class Base64ColumnStream(ReaderCursor cursor, JsonElement value) : Stream
{
    private const int ENCODED_PART = 4096;

    private readonly long RowVersion = cursor.RowVersion;
    private readonly byte[] Decoded = new byte[ENCODED_PART / 4 * 3];
    private int RawPosition = 1;
    private int DecodedStart;
    private int DecodedEnd;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw Unsupported("its length");

    public override long Position { get => throw Unsupported("its position"); set => throw Unsupported("its position"); }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        if(cursor.RowVersion != RowVersion)
            throw new DataReaderStateException("The stream of a BLOB is read while the reader is on its row: read it before moving the reader.");
        if(DecodedStart == DecodedEnd && buffer.Length > 0)
            DecodeNextPart();
        int copied = Math.Min(buffer.Length, DecodedEnd - DecodedStart);
        Decoded.AsSpan(DecodedStart, copied).CopyTo(buffer);
        DecodedStart += copied;
        return copied;
    }

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => ValueTask.FromResult(Read(buffer.Span));

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => Task.FromResult(Read(buffer, offset, count));

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw Unsupported("seeking");

    public override void SetLength(long value) => throw Unsupported("its length");

    public override void Write(byte[] buffer, int offset, int count) => throw Unsupported("writing");

    private void DecodeNextPart()
    {
        ReadOnlySpan<byte> raw = JsonMarshal.GetRawUtf8Value(value);
        int last = raw.Length - 1;
        Span<byte> encoded = stackalloc byte[ENCODED_PART];
        int length = 0;
        while(length < ENCODED_PART && RawPosition < last)
        {
            encoded[length] = raw[RawPosition] == (byte)'\\' ? Unescaped(raw) : raw[RawPosition++];
            length++;
        }
        OperationStatus status = Base64.DecodeFromUtf8(encoded[..length], Decoded, out _, out int written, isFinalBlock: RawPosition >= last);
        if(status != OperationStatus.Done)
            throw new DatatypeMismatchException("The value of a BLOB column in the row is not valid base64.");
        DecodedStart = 0;
        DecodedEnd = written;
    }

    // A JSON escape inside the base64 text: \uXXXX, or \/ and the like, which stand for their character.
    private byte Unescaped(ReadOnlySpan<byte> raw)
    {
        byte escaped = raw[RawPosition + 1];
        byte character = escaped == (byte)'u'
            ? (byte)int.Parse(raw.Slice(RawPosition + 2, 4), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture)
            : escaped;
        RawPosition += escaped == (byte)'u' ? 6 : 2;
        return character;
    }

    private static FeatureNotSupportedException Unsupported(string what) =>
        new FeatureNotSupportedException($"The stream of a BLOB column is read from the start to the end, without {what}.");
}
