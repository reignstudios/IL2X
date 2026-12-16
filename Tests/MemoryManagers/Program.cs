using System;
using System.Buffers;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

// System.Buffers.MemoryManager<T>: Memory<T> that is not a part of an array, with MemoryHandle, IPinnable,
// Memory<T>.Pin and MemoryMarshal.TryGetMemoryManager.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

/// <summary>Memory of native code, like the memory a font file is loaded into.</summary>
internal sealed unsafe class NativeMemory : MemoryManager<byte>
{
	private IntPtr pointer;
	private readonly int length;
	public int Pins;
	public int Disposed;

	public NativeMemory(int length)
	{
		pointer = Marshal.AllocHGlobal(length);
		this.length = length;
		for (int i = 0; i != length; ++i) ((byte*)pointer)[i] = (byte)(i * 3);
	}

	public override Span<byte> GetSpan()
	{
		if (pointer == IntPtr.Zero) throw new ObjectDisposedException(nameof(NativeMemory));
		return new Span<byte>((void*)pointer, length);
	}

	public override MemoryHandle Pin(int elementIndex = 0)
	{
		if ((uint)elementIndex > (uint)length) throw new ArgumentOutOfRangeException(nameof(elementIndex));
		Pins++;
		return new MemoryHandle((byte*)pointer + elementIndex, default, this);
	}

	public override void Unpin() => Pins--;

	public Memory<byte> First(int count) => CreateMemory(count);

	public Memory<byte> Part(int start, int count) => CreateMemory(start, count);

	protected override void Dispose(bool disposing)
	{
		Disposed++;
		if (pointer != IntPtr.Zero)
		{
			Marshal.FreeHGlobal(pointer);
			pointer = IntPtr.Zero;
		}
	}
}

/// <summary>Text that is kept in one array and handed out in pieces.</summary>
internal sealed class TextBuffer : MemoryManager<char>
{
	private readonly char[] characters;
	private readonly int offset;

	public TextBuffer(string text, int offset)
	{
		characters = new char[offset + text.Length];
		this.offset = offset;
		text.CopyTo(0, characters, offset, text.Length);
	}

	public override Span<char> GetSpan() => new Span<char>(characters, offset, characters.Length - offset);

	public override MemoryHandle Pin(int elementIndex = 0) => throw new NotSupportedException();

	public override void Unpin()
	{
	}

	protected override bool TryGetArray(out ArraySegment<char> segment)
	{
		segment = new ArraySegment<char>(characters, offset, characters.Length - offset);
		return true;
	}

	protected override void Dispose(bool disposing)
	{
	}
}

internal sealed class OtherText : MemoryManager<char>
{
	public override Span<char> GetSpan() => default;

	public override MemoryHandle Pin(int elementIndex = 0) => default;

	public override void Unpin()
	{
	}

	protected override void Dispose(bool disposing)
	{
	}
}

internal static class Program
{
	private static string Hex(ReadOnlySpan<byte> bytes)
	{
		string text = "";
		for (int i = 0; i != bytes.Length; ++i) text += (i == 0 ? "" : " ") + bytes[i].ToString("X2");
		return text;
	}

	private static unsafe void Native()
	{
		Console.WriteLine("-- memory of native code");

		var native = new NativeMemory(16);
		Memory<byte> all = native.Memory;
		Console.WriteLine("length " + all.Length + " empty " + all.IsEmpty);
		Console.WriteLine(Hex(all.Span));

		Memory<byte> part = all.Slice(4, 6);
		Console.WriteLine("part " + part.Length + ": " + Hex(part.Span));
		Console.WriteLine("part of the part: " + Hex(part.Slice(2).Span) + " | " + Hex(part.Slice(1, 2).Span));

		// writing through the memory changes the native memory, which every other memory of it sees
		part.Span[0] = 0xEE;
		part.Slice(5).Span[0] = 0xFF;
		Console.WriteLine(Hex(all.Span));

		ReadOnlyMemory<byte> read = part;
		Console.WriteLine("read only " + read.Length + ": " + Hex(read.Span) + " | " + Hex(read.Slice(4).Span));
		Console.WriteLine("array of it: " + Hex(read.ToArray()));

		var copy = new byte[8];
		part.CopyTo(new Memory<byte>(copy, 1, 6));
		Console.WriteLine("copied: " + Hex(copy) + ", too long: " + all.TryCopyTo(copy));

		Console.WriteLine("first: " + Hex(native.First(3).Span) + ", part: " + Hex(native.Part(13, 3).Span));
		Console.WriteLine("equal: " + all.Equals(native.Memory) + " " + part.Equals(all.Slice(4, 6)) + " " + part.Equals(all.Slice(4, 5)) + " " + all.Equals((object)native.Memory));
		Console.WriteLine("text: " + all + " / " + read);

		// memory that says it is longer than what the manager has fails when it is used
		Memory<byte> tooLong = native.First(17);
		Console.WriteLine("too long: " + tooLong.Length);
		try
		{
			Console.WriteLine(tooLong.Span.Length);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}
		try
		{
			native.Part(-1, 2);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}
		try
		{
			all.Slice(10, 7);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}

		// pinning asks the manager
		using (MemoryHandle handle = part.Pin())
		{
			Console.WriteLine("pinned " + native.Pins + ": " + ((byte*)handle.Pointer)[0].ToString("X2") + " " + ((byte*)handle.Pointer)[1].ToString("X2"));
			MemoryHandle second = read.Slice(2).Pin();
			Console.WriteLine("pinned " + native.Pins + ": " + ((byte*)second.Pointer)[0].ToString("X2"));
			second.Dispose();
			Console.WriteLine("pinned " + native.Pins + ", pointer gone: " + (second.Pointer == null));
			second.Dispose();
			Console.WriteLine("pinned " + native.Pins);
		}
		Console.WriteLine("pinned " + native.Pins);

		// the manager is the owner of the memory
		IMemoryOwner<byte> owner = native;
		Console.WriteLine("owner: " + owner.Memory.Length);
		owner.Dispose();
		Console.WriteLine("disposed " + native.Disposed);
		try
		{
			Console.WriteLine(all.Span.Length);
		}
		catch (ObjectDisposedException exception)
		{
			Console.WriteLine("ObjectDisposedException " + exception.ObjectName);
		}
	}

	// what Avalonia's text formatter does with two pieces of text that follow each other
	private static bool TryJoin(ReadOnlyMemory<char> first, ReadOnlyMemory<char> second, out ReadOnlyMemory<char> joined)
	{
		if (MemoryMarshal.TryGetString(first, out string? firstText, out int firstStart, out int firstLength)
			&& MemoryMarshal.TryGetString(second, out string? secondText, out int secondStart, out int secondLength)
			&& ReferenceEquals(firstText, secondText) && firstStart + firstLength == secondStart)
		{
			joined = firstText.AsMemory(firstStart, firstLength + secondLength);
			return true;
		}

		if (MemoryMarshal.TryGetArray(first, out ArraySegment<char> firstArray)
			&& MemoryMarshal.TryGetArray(second, out ArraySegment<char> secondArray)
			&& ReferenceEquals(firstArray.Array, secondArray.Array) && firstArray.Offset + firstArray.Count == secondArray.Offset)
		{
			joined = firstArray.Array.AsMemory(firstArray.Offset, firstArray.Count + secondArray.Count);
			return true;
		}

		if (MemoryMarshal.TryGetMemoryManager<char, MemoryManager<char>>(first, out MemoryManager<char>? firstManager, out firstStart, out firstLength)
			&& MemoryMarshal.TryGetMemoryManager<char, MemoryManager<char>>(second, out MemoryManager<char>? secondManager, out secondStart, out secondLength)
			&& ReferenceEquals(firstManager, secondManager) && firstStart + firstLength == secondStart)
		{
			joined = firstManager.Memory.Slice(firstStart, firstLength + secondLength);
			return true;
		}

		joined = default;
		return false;
	}

	private static void ShowJoin(string what, ReadOnlyMemory<char> first, ReadOnlyMemory<char> second)
	{
		Console.WriteLine(what + ": " + (TryJoin(first, second, out ReadOnlyMemory<char> joined) ? "[" + joined + "]" : "not joined"));
	}

	private static void Text()
	{
		Console.WriteLine("-- text of a manager");

		var buffer = new TextBuffer("the quick brown fox", 5);
		Memory<char> all = buffer.Memory;
		Console.WriteLine(all.Length + " [" + all + "] [" + all.Slice(4, 5) + "] [" + ((ReadOnlyMemory<char>)all).Slice(10) + "]");

		Console.WriteLine("manager: " + MemoryMarshal.TryGetMemoryManager<char, TextBuffer>(all.Slice(4, 5), out TextBuffer? found, out int start, out int length)
			+ " " + ReferenceEquals(found, buffer) + " " + start + " " + length);
		Console.WriteLine("manager of the base type: " + MemoryMarshal.TryGetMemoryManager<char, MemoryManager<char>>(all, out MemoryManager<char>? manager) + " " + ReferenceEquals(manager, buffer));
		Console.WriteLine("manager of another type: " + MemoryMarshal.TryGetMemoryManager<char, OtherText>(all, out OtherText? other, out start, out length) + " " + (other == null) + " " + start + " " + length);
		Console.WriteLine("manager of an array: " + MemoryMarshal.TryGetMemoryManager<char, TextBuffer>(new char[4], out found) + " " + (found == null));
		Console.WriteLine("manager of a string: " + MemoryMarshal.TryGetMemoryManager<char, TextBuffer>("text".AsMemory(), out found, out start, out length) + " " + (found == null));
		Console.WriteLine("manager of nothing: " + MemoryMarshal.TryGetMemoryManager<char, TextBuffer>(default, out found));
		Console.WriteLine("string of it: " + MemoryMarshal.TryGetString(all, out string? text, out start, out length) + " " + (text == null));

		// a manager may say that its memory is an array
		Console.WriteLine("array: " + MemoryMarshal.TryGetArray<char>(all.Slice(4, 5), out ArraySegment<char> segment) + " " + segment.Offset + " " + segment.Count + " " + segment.Array!.Length
			+ " [" + new string(segment.Array, segment.Offset, segment.Count) + "]");
		Console.WriteLine("array of native memory: " + MemoryMarshal.TryGetArray<byte>(new NativeMemory(4).Memory, out ArraySegment<byte> none) + " " + (none.Array == null));

		ShowJoin("manager", all.Slice(0, 3), all.Slice(3, 6));
		ShowJoin("manager with a gap", all.Slice(0, 3), all.Slice(4, 5));
		ShowJoin("two managers", all.Slice(0, 3), new TextBuffer("abc", 0).Memory);
		string words = "one two three";
		ShowJoin("string", words.AsMemory(0, 4), words.AsMemory(4, 3));
		char[] array = "four five six".ToCharArray();
		ShowJoin("array", array.AsMemory(5, 4), array.AsMemory(9));
		ShowJoin("string and array", words.AsMemory(0, 4), array.AsMemory(4));
		ShowJoin("manager and string", all.Slice(0, 3), words.AsMemory(3));
	}

	private static unsafe void Pinning()
	{
		Console.WriteLine("-- pinning arrays and strings");

		int[] numbers = { 10, 20, 30, 40, 50 };
		Memory<int> memory = numbers.AsMemory(1, 3);
		using (MemoryHandle handle = memory.Pin())
		{
			int* pointer = (int*)handle.Pointer;
			Console.WriteLine(pointer[0] + " " + pointer[1] + " " + pointer[2]);
			pointer[1] = 99;
			GC.Collect();
			Console.WriteLine(pointer[1] + " " + numbers[2]);
		}

		ReadOnlyMemory<char> text = "pinned text".AsMemory(7);
		MemoryHandle textHandle = text.Pin();
		Console.WriteLine(new string((char*)textHandle.Pointer, 0, text.Length));
		textHandle.Dispose();
		Console.WriteLine(textHandle.Pointer == null);

		MemoryHandle nothing = default(Memory<byte>).Pin();
		Console.WriteLine(nothing.Pointer == null);
		nothing.Dispose();

		// a handle somebody makes: the memory, a handle of the garbage collector to free, something to unpin
		var native = new NativeMemory(4);
		GCHandle kept = GCHandle.Alloc(numbers);
		var made = new MemoryHandle(null, kept, native);
		native.Pins = 1;
		made.Dispose();
		Console.WriteLine("unpinned " + native.Pins);
		made.Dispose();
		Console.WriteLine("unpinned once " + native.Pins);
		((IDisposable)native).Dispose();
	}

	private static async Task Streams()
	{
		Console.WriteLine("-- streams");

		// a stream reads into and writes from memory of a manager like any other memory
		var native = new NativeMemory(8);
		var stream = new MemoryStream();
		await stream.WriteAsync(native.Memory.Slice(2, 4));
		Console.WriteLine("written: " + Hex(stream.ToArray()));

		stream = new MemoryStream(new byte[] { 1, 2, 3, 4, 5 });
		int read = await stream.ReadAsync(native.Memory.Slice(1, 3));
		Console.WriteLine("read " + read + ": " + Hex(native.Memory.Span));
		read = await stream.ReadAsync(native.Memory.Slice(5));
		Console.WriteLine("read " + read + ": " + Hex(native.Memory.Span));
		((IDisposable)native).Dispose();
	}

	private static void Main()
	{
		Native();
		Text();
		Pinning();
		Streams().GetAwaiter().GetResult();
	}
}
