namespace Chess.Api.Infrastructure;

internal sealed class ConcatenatedReadStream(IEnumerable<byte[]> fragments) : Stream
{
    private readonly IEnumerator<byte[]> _fragments = fragments.GetEnumerator();
    private byte[]? _current;
    private int _position;

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        var copied = 0;
        while (copied < buffer.Length)
        {
            if (_current is null || _position >= _current.Length)
            {
                if (!_fragments.MoveNext()) break;
                _current = _fragments.Current;
                _position = 0;
                continue;
            }
            var length = Math.Min(buffer.Length - copied, _current.Length - _position);
            _current.AsSpan(_position, length).CopyTo(buffer.Slice(copied, length));
            _position += length;
            copied += length;
        }
        return copied;
    }

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => ValueTask.FromResult(Read(buffer.Span));
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing) _fragments.Dispose();
        base.Dispose(disposing);
    }
}
