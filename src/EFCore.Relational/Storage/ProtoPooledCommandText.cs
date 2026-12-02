// PROTOTYPE (span CommandText): not part of EF Core.

using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text;

namespace Microsoft.EntityFrameworkCore.Storage;

/// <summary>
/// PROTOTYPE: command text held in a buffer rented from <see cref="ArrayPool{T}"/>, for commands EF uses once and
/// doesn't cache. Whoever owns it returns it with <see cref="Return"/>.
/// </summary>
internal sealed class ProtoPooledCommandText
{
    private char[]? _buffer;
    private readonly int _length;

    private ProtoPooledCommandText(char[] buffer, int length)
    {
        _buffer = buffer;
        _length = length;
    }

    public ReadOnlySpan<char> Span
        => (_buffer ?? throw new InvalidOperationException("PROTOTYPE: pooled command text used after it was returned.")).AsSpan(0, _length);

    public override string ToString()
        => new(Span);

    public void Return()
    {
        if (_buffer is { } buffer)
        {
            _buffer = null;
            ArrayPool<char>.Shared.Return(buffer);
        }
    }

    public static ProtoPooledCommandText From(IndentedStringBuilder builder)
    {
        var stringBuilder = InnerBuilder(builder);
        var buffer = ArrayPool<char>.Shared.Rent(Math.Max(1, stringBuilder.Length));
        stringBuilder.CopyTo(0, buffer.AsSpan(), stringBuilder.Length);
        return new ProtoPooledCommandText(buffer, stringBuilder.Length);
    }

    // IndentedStringBuilder lives in Microsoft.EntityFrameworkCore.dll and doesn't expose its StringBuilder; a real
    // change would add a CopyTo/GetChunks API to it instead of this accessor.
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_stringBuilder")]
    private static extern ref StringBuilder InnerBuilder(IndentedStringBuilder builder);
}
