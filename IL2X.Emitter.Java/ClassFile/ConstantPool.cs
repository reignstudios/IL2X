namespace IL2X.Emitter.Java.ClassFile;

/// <summary>
/// The constant pool of one class: every name, descriptor and constant the class uses, each once. The
/// methods give the index of an entry and add it when the pool does not have it yet.
///
/// Only the kinds every JVM since Java 1.0 reads are written here (no method handles, no dynamic constants).
/// </summary>
public sealed class ConstantPool
{
	private const int TagUtf8 = 1, TagInteger = 3, TagFloat = 4, TagLong = 5, TagDouble = 6, TagClass = 7, TagString = 8;
	private const int TagField = 9, TagMethod = 10, TagInterfaceMethod = 11, TagNameAndType = 12;

	/// <summary>The number of entries a pool can have: an index is 16 bits, and index 0 names nothing.</summary>
	public const int MostEntries = 65535;

	/// <summary>The most bytes a text can have in a class file, which stores its length in 16 bits.</summary>
	public const int MostTextBytes = 65535;

	private readonly record struct Key(int Tag, long Number, string? Text);

	private readonly Dictionary<Key, int> indices = [];
	private readonly ByteWriter entries = new(1024);
	private int next = 1;

	/// <summary>What the class file calls constant_pool_count: one more than the highest index in use.</summary>
	public int Count => next;

	public int Utf8(string text)
	{
		var key = new Key(TagUtf8, 0, text);
		if (indices.TryGetValue(key, out int index)) return index;

		int length = ModifiedUtf8.Length(text);
		if (length > MostTextBytes) throw new ClassFileLimitException($"a text of {length} bytes does not fit into a class file, which has room for {MostTextBytes}");
		index = Add(key, 1);
		entries.U1(TagUtf8);
		entries.U2(length);
		ModifiedUtf8.Write(text, entries);
		return index;
	}

	/// <summary>A class by its internal name (<c>java/lang/String</c>), or an array type by its descriptor (<c>[I</c>).</summary>
	public int Class(string name) => Reference(TagClass, name);

	public int String(string text) => Reference(TagString, text);

	public int Integer(int value)
	{
		var key = new Key(TagInteger, value, null);
		if (indices.TryGetValue(key, out int index)) return index;
		index = Add(key, 1);
		entries.U1(TagInteger);
		entries.U4(value);
		return index;
	}

	/// <summary>A float constant by its bits, so that -0 and each NaN stay what they are.</summary>
	public int Float(float value)
	{
		int bits = BitConverter.SingleToInt32Bits(value);
		var key = new Key(TagFloat, bits, null);
		if (indices.TryGetValue(key, out int index)) return index;
		index = Add(key, 1);
		entries.U1(TagFloat);
		entries.U4(bits);
		return index;
	}

	public int Long(long value)
	{
		var key = new Key(TagLong, value, null);
		if (indices.TryGetValue(key, out int index)) return index;
		index = Add(key, 2);
		entries.U1(TagLong);
		entries.U8(value);
		return index;
	}

	public int Double(double value)
	{
		long bits = BitConverter.DoubleToInt64Bits(value);
		var key = new Key(TagDouble, bits, null);
		if (indices.TryGetValue(key, out int index)) return index;
		index = Add(key, 2);
		entries.U1(TagDouble);
		entries.U8(bits);
		return index;
	}

	public int NameAndType(string name, string descriptor)
	{
		int nameIndex = Utf8(name);
		int descriptorIndex = Utf8(descriptor);
		return Pair(TagNameAndType, nameIndex, descriptorIndex);
	}

	public int Field(string owner, string name, string descriptor) => Member(TagField, owner, name, descriptor);

	public int Method(string owner, string name, string descriptor) => Member(TagMethod, owner, name, descriptor);

	public int InterfaceMethod(string owner, string name, string descriptor) => Member(TagInterfaceMethod, owner, name, descriptor);

	public void WriteTo(ByteWriter output)
	{
		output.U2(next);
		output.Bytes(entries);
	}

	private int Reference(int tag, string text)
	{
		var key = new Key(tag, 0, text);
		if (indices.TryGetValue(key, out int index)) return index;
		int textIndex = Utf8(text);
		index = Add(key, 1);
		entries.U1(tag);
		entries.U2(textIndex);
		return index;
	}

	private int Member(int tag, string owner, string name, string descriptor)
	{
		int classIndex = Class(owner);
		int nameAndType = NameAndType(name, descriptor);
		return Pair(tag, classIndex, nameAndType);
	}

	private int Pair(int tag, int first, int second)
	{
		var key = new Key(tag, ((long)first << 16) | (uint)second, null);
		if (indices.TryGetValue(key, out int index)) return index;
		index = Add(key, 1);
		entries.U1(tag);
		entries.U2(first);
		entries.U2(second);
		return index;
	}

	/// <summary>Takes the next index. A long or a double takes two: the index behind it names nothing.</summary>
	private int Add(Key key, int slots)
	{
		if (next + slots - 1 > MostEntries) throw new ClassFileLimitException($"the class needs more than {MostEntries} constants, which is all a class file has room for");
		int index = next;
		next += slots;
		indices.Add(key, index);
		return index;
	}
}

/// <summary>
/// The encoding of texts in class files. It differs from UTF-8 in two places: the character 0 is two bytes,
/// so that no text has a zero byte, and a character outside the first 65536 is its two UTF-16 halves, each
/// as three bytes. So every sequence of UTF-16 units has an encoding, a half without its other half too,
/// which is what a .NET string can hold.
/// </summary>
public static class ModifiedUtf8
{
	public static int Length(string text)
	{
		int length = 0;
		foreach (char c in text) length += c is >= '\u0001' and <= '\u007F' ? 1 : c <= '\u07FF' ? 2 : 3;
		return length;
	}

	public static void Write(string text, ByteWriter output)
	{
		foreach (char c in text)
		{
			if (c is >= '\u0001' and <= '\u007F')
			{
				output.U1(c);
			}
			else if (c <= '\u07FF')
			{
				output.U1(0xC0 | (c >> 6));
				output.U1(0x80 | (c & 0x3F));
			}
			else
			{
				output.U1(0xE0 | (c >> 12));
				output.U1(0x80 | ((c >> 6) & 0x3F));
				output.U1(0x80 | (c & 0x3F));
			}
		}
	}
}
