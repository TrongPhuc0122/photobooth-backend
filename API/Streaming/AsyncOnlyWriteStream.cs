namespace API.Streaming;

// Kestrel cam ghi dong bo vao Response.Body, nhung ZipArchive (ca API async cua .NET 10) van ghi dong bo
// cac phan nho (header entry, data descriptor, central directory). Wrapper nay gom cac lan ghi dong bo
// vao bo dem, va day ra stream that bang async o lan ghi async / FlushAsync / DrainAsync ke tiep (giu dung thu tu).
// Du lieu file lon di qua WriteAsync nen bo dem chi chua vai KB.
public sealed class AsyncOnlyWriteStream : Stream
{
    private readonly Stream _inner;
    private readonly MemoryStream _pending = new();

    public AsyncOnlyWriteStream(Stream inner) => _inner = inner;

    public override bool CanRead => false;
    public override bool CanSeek => false;
    public override bool CanWrite => true;
    public override long Length => throw new NotSupportedException();
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override void Write(byte[] buffer, int offset, int count) => _pending.Write(buffer, offset, count);
    public override void Write(ReadOnlySpan<byte> buffer) => _pending.Write(buffer);

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        await DrainAsync(cancellationToken);
        await _inner.WriteAsync(buffer, cancellationToken);
    }

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    // Flush dong bo: giu lai, day ra o lan async ke tiep
    public override void Flush() { }

    public override async Task FlushAsync(CancellationToken cancellationToken)
    {
        await DrainAsync(cancellationToken);
        await _inner.FlushAsync(cancellationToken);
    }

    // Goi sau khi dong ZipArchive de day phan cuoi (central directory) ra
    public async Task DrainAsync(CancellationToken cancellationToken)
    {
        if (_pending.Length == 0) return;
        await _inner.WriteAsync(_pending.GetBuffer().AsMemory(0, (int)_pending.Length), cancellationToken);
        _pending.SetLength(0);
    }

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
}
