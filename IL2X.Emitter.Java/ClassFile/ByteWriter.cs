namespace IL2X.Emitter.Java.ClassFile;

/// <summary>Bytes in the order of a class file: every number has its highest byte first.</summary>
public sealed class ByteWriter
{
	private byte[] buffer;

	public ByteWriter(int capacity = 256)
	{
		buffer = new byte[capacity];
	}

	public int Length { get; private set; }

	public void U1(int value)
	{
		Reserve(1);
		buffer[Length++] = (byte)value;
	}

	public void U2(int value)
	{
		Reserve(2);
		buffer[Length++] = (byte)(value >> 8);
		buffer[Length++] = (byte)value;
	}

	public void U4(int value)
	{
		Reserve(4);
		buffer[Length++] = (byte)(value >> 24);
		buffer[Length++] = (byte)(value >> 16);
		buffer[Length++] = (byte)(value >> 8);
		buffer[Length++] = (byte)value;
	}

	public void U8(long value)
	{
		U4((int)(value >> 32));
		U4((int)value);
	}

	public void Bytes(ReadOnlySpan<byte> bytes)
	{
		Reserve(bytes.Length);
		bytes.CopyTo(buffer.AsSpan(Length));
		Length += bytes.Length;
	}

	public void Bytes(ByteWriter other) => Bytes(other.Written);

	public ReadOnlySpan<byte> Written => buffer.AsSpan(0, Length);

	public byte[] ToArray() => Written.ToArray();

	private void Reserve(int count)
	{
		if (Length + count <= buffer.Length) return;
		Array.Resize(ref buffer, Math.Max(buffer.Length * 2, Length + count));
	}
}

/// <summary>
/// Thrown when a class would need more than the format of class files has room for: more than 65535 entries
/// in the constant pool, more than 65535 bytes of code in one method, a text constant above 65535 bytes.
/// The emitter makes an error of it that names the type or the method.
/// </summary>
public sealed class ClassFileLimitException : Exception
{
	public ClassFileLimitException(string message) : base(message) { }
}
