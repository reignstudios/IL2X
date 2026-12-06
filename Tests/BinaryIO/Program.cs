using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

// Streams in memory, binary and text readers and writers, paths and the text helpers of File.
//
// ExpectedOutput.txt is the output of this very program on .NET, so everything printed here is the same
// on .NET and IL2X: text is written with explicit line ends, paths are shown with '/' and what depends on
// the system is compared with what that system is known to do instead of being printed.
// The files are created in the current directory, which the test runner sets to the directory of the program.
internal static unsafe class Program
{
	private const string TextName = "il2x-binaryio-text.txt";
	private const string DataName = "il2x-binaryio-data.bin";

	private static int Main()
	{
		File.Delete(TextName);
		File.Delete(DataName);

		MemoryStreams();
		FixedMemoryStreams();
		StreamDefaults();
		NullStream();
		UnmanagedStreams();
		BinaryNumbers();
		BinaryText();
		BinaryErrors();
		Writers();
		Readers();
		TextDefaults();
		StringReaders();
		Paths();
		PlatformPaths();
		Files();

		File.Delete(TextName);
		File.Delete(DataName);
		Console.WriteLine();
		Console.WriteLine(File.Exists(TextName) || File.Exists(DataName) ? "files left behind" : "done");
		return 0;
	}

	// ---- helpers ----

	private static void Section(string name)
	{
		Console.WriteLine();
		Console.WriteLine("== " + name);
	}

	/// <summary>Runs the action and names the exception it throws.</summary>
	private static string Thrown(Action action)
	{
		try
		{
			action();
			return "nothing";
		}
		catch (FileNotFoundException) { return "FileNotFoundException"; }
		catch (EndOfStreamException) { return "EndOfStreamException"; }
		catch (IOException) { return "IOException"; }
		catch (ObjectDisposedException) { return "ObjectDisposedException"; }
		catch (NotSupportedException) { return "NotSupportedException"; }
		catch (ArgumentNullException) { return "ArgumentNullException"; }
		catch (ArgumentOutOfRangeException) { return "ArgumentOutOfRangeException"; }
		catch (ArgumentException) { return "ArgumentException"; }
		catch (UnauthorizedAccessException) { return "UnauthorizedAccessException"; }
		catch (InvalidOperationException) { return "InvalidOperationException"; }
		catch (IndexOutOfRangeException) { return "IndexOutOfRangeException"; }
		catch (Exception) { return "Exception"; }
	}

	private static string Join(byte[] values) => Join(values, 0, values.Length);

	private static string Join(byte[] values, int index, int count)
	{
		string text = "[";
		for (int i = 0; i != count; ++i) text += (i == 0 ? "" : " ") + values[index + i].ToString();
		return text + "]";
	}

	/// <summary>The text with everything but printable ASCII shown as its number.</summary>
	private static string Show(string? text)
	{
		if (text == null) return "null";

		string result = "'";
		for (int i = 0; i != text.Length; ++i)
		{
			char c = text[i];
			if (c == '\n') result += "\\n";
			else if (c == '\r') result += "\\r";
			else if (c >= ' ' && c < 127) result += c.ToString();
			else result += "<" + ((int)c).ToString() + ">";
		}
		return result + "'";
	}

	private static string Show(char[] chars) => Show(new string(chars));

	private static string Show(int character) => character < 0 ? character.ToString() : Show(((char)character).ToString());

	private static uint Hash(uint hash, int value) => (hash ^ (uint)value) * 16777619u;

	private static uint Hash(byte[] bytes, int count)
	{
		uint hash = 2166136261u;
		for (int i = 0; i != count; ++i) hash = Hash(hash, bytes[i]);
		return hash;
	}

	private static uint Hash(string text)
	{
		uint hash = 2166136261u;
		for (int i = 0; i != text.Length; ++i) hash = Hash(hash, text[i]);
		return hash;
	}

	private static byte Pattern(int index) => (byte)(index * 7 + (index >> 8));

	/// <summary>Text with characters of one to four UTF-8 bytes and all three line ends.</summary>
	private static string MixedText(int length)
	{
		char[] chars = new char[length];
		int i = 0;
		int n = 0;
		while (i < length)
		{
			++n;
			if (n % 53 == 0 && i + 1 < length)
			{
				chars[i++] = '\uD83D';
				chars[i++] = (char)(0xDE00 + n % 64);
			}
			else if (n % 41 == 0 && i + 1 < length)
			{
				chars[i++] = '\r';
				chars[i++] = '\n';
			}
			else if (n % 29 == 0) chars[i++] = '\n';
			else if (n % 97 == 0) chars[i++] = '\r';
			else if (n % 7 == 0) chars[i++] = (char)(0x20AC + n % 16);
			else if (n % 5 == 0) chars[i++] = (char)(0xE0 + n % 24);
			else chars[i++] = (char)('a' + n % 26);
		}
		return new string(chars);
	}

	/// <summary>
	/// A stream that only has what a stream must have, to see what the base class does with it. It hands out
	/// a few bytes at a time and can pretend that it cannot seek.
	/// </summary>
	private sealed class ChunkStream : Stream
	{
		private readonly byte[] _data;
		private readonly int _chunk;
		private readonly bool _seekable;
		private int _length;
		private int _position;

		public int Reads;
		public int Writes;
		public int Flushes;
		public bool Closed;

		public ChunkStream(byte[] data, int length, int chunk, bool seekable)
		{
			_data = data;
			_length = length;
			_chunk = chunk;
			_seekable = seekable;
		}

		public override bool CanRead => true;
		public override bool CanSeek => _seekable;
		public override bool CanWrite => true;

		public override long Length
		{
			get
			{
				if (!_seekable) throw new NotSupportedException();
				return _length;
			}
		}

		public override long Position
		{
			get
			{
				if (!_seekable) throw new NotSupportedException();
				return _position;
			}
			set
			{
				if (!_seekable) throw new NotSupportedException();
				_position = (int)value;
			}
		}

		public override void Flush() => ++Flushes;

		public override int Read(byte[] buffer, int offset, int count)
		{
			++Reads;
			int n = _length - _position;
			if (n > count) n = count;
			if (n > _chunk) n = _chunk;
			if (n <= 0) return 0;

			Array.Copy(_data, _position, buffer, offset, n);
			_position += n;
			return n;
		}

		public override long Seek(long offset, SeekOrigin origin)
		{
			if (!_seekable) throw new NotSupportedException();

			if (origin == SeekOrigin.Begin) _position = (int)offset;
			else if (origin == SeekOrigin.Current) _position += (int)offset;
			else _position = _length + (int)offset;
			return _position;
		}

		public override void SetLength(long value) => _length = (int)value;

		public override void Write(byte[] buffer, int offset, int count)
		{
			++Writes;
			Array.Copy(buffer, offset, _data, _position, count);
			_position += count;
			if (_position > _length) _length = _position;
		}

		protected override void Dispose(bool disposing)
		{
			Closed = true;
			base.Dispose(disposing);
		}
	}

	// ---- MemoryStream that grows ----

	private static void MemoryStreams()
	{
		Section("MemoryStream");
		var stream = new MemoryStream();
		Console.WriteLine(stream.CanRead + " " + stream.CanSeek + " " + stream.CanWrite + " " + stream.CanTimeout);
		Console.WriteLine(stream.Length + " " + stream.Position + " " + stream.Capacity);

		stream.WriteByte(1);
		Console.WriteLine(stream.Length + " " + stream.Position + " " + stream.Capacity);

		byte[] block = new byte[300];
		for (int i = 0; i != block.Length; ++i) block[i] = Pattern(i);
		stream.Write(block, 0, block.Length);
		Console.WriteLine(stream.Length + " " + stream.Position + " " + stream.Capacity);
		stream.Write(new ReadOnlySpan<byte>(block, 10, 5));
		stream.Write(block, 0, 0);
		Console.WriteLine(stream.Length + " " + stream.Position + " " + stream.Capacity);

		// reading
		stream.Position = 0;
		byte[] buffer = new byte[8];
		Console.WriteLine(stream.ReadByte() + " " + stream.ReadByte() + " " + stream.Read(buffer, 2, 4) + " " + Join(buffer) + " " + stream.Position);
		Console.WriteLine(stream.Read(new Span<byte>(buffer, 0, 3)) + " " + Join(buffer) + " " + stream.Position);
		Console.WriteLine(stream.Read(buffer, 0, 0) + " " + stream.Read(Span<byte>.Empty));

		// seeking
		Console.WriteLine(stream.Seek(-2, SeekOrigin.End) + " " + stream.Read(buffer, 0, 8) + " " + buffer[0] + " " + buffer[1] + " " + stream.ReadByte() + " " + stream.Read(buffer, 0, 8));
		Console.WriteLine(stream.Seek(3, SeekOrigin.Begin) + " " + stream.Seek(4, SeekOrigin.Current) + " " + stream.Seek(-1, SeekOrigin.Current) + " " + stream.Seek(0, SeekOrigin.End) + " " + stream.Position);
		Console.WriteLine(Thrown(() => stream.Seek(-1, SeekOrigin.Begin)));
		Console.WriteLine(Thrown(() => stream.Seek(-400, SeekOrigin.End)));
		Console.WriteLine(Thrown(() => stream.Seek(0, (SeekOrigin)7)));
		Console.WriteLine(Thrown(() => stream.Position = -1));
		Console.WriteLine(stream.Position);

		// writing behind the end leaves zeros in between
		stream.Position = stream.Length + 10;
		Console.WriteLine(stream.Length + " " + stream.Position + " " + stream.ReadByte());
		stream.WriteByte(99);
		byte[] all = stream.ToArray();
		Console.WriteLine(stream.Length + " " + all.Length + " " + Join(all, 304, 13));
		stream.Position = stream.Length + 3;
		stream.Write(block, 1, 2);
		all = stream.ToArray();
		Console.WriteLine(stream.Length + " " + Join(all, 316, 6));

		// length
		stream.SetLength(5);
		Console.WriteLine(stream.Length + " " + stream.Position + " " + Join(stream.ToArray()));
		stream.SetLength(12);
		Console.WriteLine(stream.Length + " " + stream.Position + " " + Join(stream.ToArray()));
		stream.Position = 2;
		stream.SetLength(8);
		Console.WriteLine(stream.Length + " " + stream.Position);
		Console.WriteLine(Thrown(() => stream.SetLength(-1)));

		// capacity
		Console.WriteLine(stream.Capacity + " " + stream.GetBuffer().Length);
		stream.Capacity = 1000;
		Console.WriteLine(stream.Capacity + " " + stream.GetBuffer().Length + " " + stream.Length + " " + Join(stream.ToArray()));
		stream.Capacity = 8;
		Console.WriteLine(stream.Capacity + " " + stream.GetBuffer().Length);
		Console.WriteLine(Thrown(() => stream.Capacity = 7));
		stream.WriteByte(50);
		stream.Position = 8;
		stream.WriteByte(51);
		Console.WriteLine(stream.Capacity + " " + Join(stream.ToArray()));

		var sized = new MemoryStream(10);
		Console.WriteLine(sized.Capacity + " " + sized.Length);
		sized.Write(block, 0, 10);
		Console.WriteLine(sized.Capacity + " " + sized.Length);
		sized.WriteByte(1);
		Console.WriteLine(sized.Capacity + " " + sized.Length);
		sized.Write(block, 0, 300);
		sized.Write(block, 0, 300);
		Console.WriteLine(sized.Capacity + " " + sized.Length + " " + Hash(sized.GetBuffer(), (int)sized.Length));

		// to other streams
		var target = new MemoryStream();
		stream.Position = 3;
		stream.WriteTo(target);
		Console.WriteLine(target.Length + " " + stream.Position);
		stream.CopyTo(target);
		Console.WriteLine(target.Length + " " + stream.Position + " " + Join(target.ToArray()));
		stream.CopyTo(target, 1);
		Console.WriteLine(target.Length);
		Console.WriteLine(Thrown(() => stream.WriteTo(null!)));
		Console.WriteLine(Thrown(() => stream.CopyTo(null!)));
		Console.WriteLine(Thrown(() => stream.CopyTo(target, 0)));

		// arguments
		Console.WriteLine(Thrown(() => stream.Read(null!, 0, 1)));
		Console.WriteLine(Thrown(() => stream.Read(buffer, -1, 1)));
		Console.WriteLine(Thrown(() => stream.Read(buffer, 0, 9)));
		Console.WriteLine(Thrown(() => stream.Write(null!, 0, 1)));
		Console.WriteLine(Thrown(() => stream.Write(buffer, 5, 4)));
		Console.WriteLine(Thrown(() => new MemoryStream(-1)));

		// closed: only the content can still be taken
		stream.Flush();
		stream.Dispose();
		stream.Dispose();
		stream.Flush();
		Console.WriteLine(stream.CanRead + " " + stream.CanSeek + " " + stream.CanWrite + " " + stream.ToArray().Length + " " + stream.GetBuffer().Length);
		Console.WriteLine(Thrown(() => stream.ReadByte()));
		Console.WriteLine(Thrown(() => stream.Read(buffer, 0, 1)));
		Console.WriteLine(Thrown(() => stream.WriteByte(1)));
		Console.WriteLine(Thrown(() => stream.Write(buffer, 0, 1)));
		Console.WriteLine(Thrown(() => { long length = stream.Length; }));
		Console.WriteLine(Thrown(() => { long position = stream.Position; }));
		Console.WriteLine(Thrown(() => { int capacity = stream.Capacity; }));
		Console.WriteLine(Thrown(() => stream.Seek(0, SeekOrigin.Begin)));
		Console.WriteLine(Thrown(() => stream.SetLength(1)));
		Console.WriteLine(Thrown(() => stream.WriteTo(target)));
		Console.WriteLine(Thrown(() => stream.CopyTo(target)));
		Console.WriteLine(Thrown(() => target.CopyTo(stream)));
	}

	// ---- MemoryStream over an array of the caller ----

	private static void FixedMemoryStreams()
	{
		Section("MemoryStream over an array");
		byte[] data = new byte[10];
		for (int i = 0; i != data.Length; ++i) data[i] = (byte)(i + 1);
		byte[] three = new byte[] { 70, 71, 72 };

		var stream = new MemoryStream(data);
		Console.WriteLine(stream.CanRead + " " + stream.CanSeek + " " + stream.CanWrite + " " + stream.Length + " " + stream.Position + " " + stream.Capacity);
		stream.Position = 2;
		stream.Write(three, 0, 3);
		stream.WriteByte(73);
		Console.WriteLine(Join(data) + " " + stream.Position);

		// it cannot grow
		stream.Position = 8;
		Console.WriteLine(Thrown(() => stream.Write(three, 0, 3)));
		Console.WriteLine(Thrown(() => stream.Write(new ReadOnlySpan<byte>(three))));
		stream.Write(three, 0, 2);
		Console.WriteLine(Thrown(() => stream.WriteByte(1)));
		Console.WriteLine(Join(data) + " " + stream.Position + " " + stream.ReadByte());

		stream.SetLength(5);
		Console.WriteLine(stream.Length + " " + stream.Position + " " + stream.Capacity + " " + Join(stream.ToArray()));
		stream.SetLength(10);
		Console.WriteLine(stream.Length + " " + stream.Position + " " + Join(data));
		Console.WriteLine(Thrown(() => stream.SetLength(11)));
		stream.Capacity = 10;
		Console.WriteLine(Thrown(() => stream.Capacity = 11));
		Console.WriteLine(Thrown(() => stream.GetBuffer()));

		// read only
		var readOnly = new MemoryStream(data, false);
		Console.WriteLine(readOnly.CanRead + " " + readOnly.CanWrite + " " + readOnly.ReadByte());
		Console.WriteLine(Thrown(() => readOnly.WriteByte(1)));
		Console.WriteLine(Thrown(() => readOnly.Write(three, 0, 3)));
		Console.WriteLine(Thrown(() => readOnly.SetLength(3)));
		Console.WriteLine(Thrown(() => stream.CopyTo(readOnly)));

		// a part of the array
		for (int i = 0; i != data.Length; ++i) data[i] = (byte)(i + 1);
		var part = new MemoryStream(data, 2, 5);
		Console.WriteLine(part.Length + " " + part.Position + " " + part.Capacity + " " + part.ReadByte() + " " + Join(part.ToArray()));
		Console.WriteLine(part.Seek(0, SeekOrigin.End) + " " + part.ReadByte() + " " + part.Seek(-5, SeekOrigin.End) + " " + part.Seek(1, SeekOrigin.Begin) + " " + part.ReadByte());
		Console.WriteLine(Thrown(() => part.Seek(-6, SeekOrigin.End)));
		Console.WriteLine(Thrown(() => part.Seek(-1, SeekOrigin.Begin)));
		part.Position = 4;
		part.WriteByte(200);
		Console.WriteLine(Thrown(() => part.WriteByte(201)));
		Console.WriteLine(Join(data) + " " + part.Position);
		part.SetLength(2);
		Console.WriteLine(part.Length + " " + part.Position + " " + Join(part.ToArray()));
		part.SetLength(4);
		Console.WriteLine(part.Length + " " + Join(part.ToArray()) + " " + Join(data));
		Console.WriteLine(Thrown(() => part.GetBuffer()));

		var target = new MemoryStream();
		part.WriteTo(target);
		part.Position = 1;
		part.CopyTo(target);
		Console.WriteLine(Join(target.ToArray()));

		var visible = new MemoryStream(data, 2, 5, true, true);
		Console.WriteLine(ReferenceEquals(visible.GetBuffer(), data) + " " + visible.CanWrite);
		var hidden = new MemoryStream(data, 2, 5, false);
		Console.WriteLine(hidden.CanWrite + " " + Thrown(() => hidden.GetBuffer()));

		Console.WriteLine(Thrown(() => new MemoryStream(null!)));
		Console.WriteLine(Thrown(() => new MemoryStream(data, -1, 2)));
		Console.WriteLine(Thrown(() => new MemoryStream(data, 2, -1)));
		Console.WriteLine(Thrown(() => new MemoryStream(data, 2, 9)));
		Console.WriteLine(new MemoryStream(data, 10, 0).Length + " " + new MemoryStream(Array.Empty<byte>()).ReadByte());
	}

	// ---- what Stream itself does for a stream that only reads and writes arrays ----

	private static void StreamDefaults()
	{
		Section("Stream");
		byte[] data = new byte[64];
		for (int i = 0; i != 20; ++i) data[i] = (byte)(i + 10);

		var stream = new ChunkStream(data, 20, 3, true);
		byte[] buffer = new byte[16];
		Console.WriteLine(stream.CanTimeout + " " + stream.ReadByte() + " " + stream.Reads);
		Console.WriteLine(stream.Read(new Span<byte>(buffer, 0, 8)) + " " + Join(buffer, 0, 4) + " " + stream.Reads);
		Console.WriteLine(stream.Read(Span<byte>.Empty) + " " + stream.Position);

		stream.ReadExactly(buffer, 1, 7);
		Console.WriteLine(Join(buffer, 0, 9) + " " + stream.Position);
		stream.ReadExactly(new Span<byte>(buffer, 0, 5));
		Console.WriteLine(Join(buffer, 0, 6) + " " + stream.Position);
		stream.ReadExactly(buffer, 0, 0);
		stream.ReadExactly(Span<byte>.Empty);
		Console.WriteLine(Thrown(() => stream.ReadExactly(buffer, 0, 5)) + " " + stream.Position);
		Console.WriteLine(Thrown(() => stream.ReadExactly(buffer, 0, 17)));
		Console.WriteLine(Thrown(() => stream.ReadExactly(null!, 0, 1)));

		stream.Position = 10;
		Console.WriteLine(stream.ReadAtLeast(new Span<byte>(buffer, 0, 16), 4) + " " + stream.Position);
		Console.WriteLine(stream.ReadAtLeast(new Span<byte>(buffer, 0, 16), 8, false) + " " + stream.Position);
		Console.WriteLine(stream.ReadAtLeast(new Span<byte>(buffer, 0, 16), 1, false) + " " + stream.ReadAtLeast(new Span<byte>(buffer, 0, 16), 0));
		Console.WriteLine(Thrown(() => stream.ReadAtLeast(new Span<byte>(buffer, 0, 16), 1)));
		Console.WriteLine(Thrown(() => stream.ReadAtLeast(new Span<byte>(buffer, 0, 4), 5)));
		Console.WriteLine(Thrown(() => stream.ReadAtLeast(new Span<byte>(buffer, 0, 4), -1)));
		Console.WriteLine(stream.ReadByte());

		// writing
		stream.Position = 20;
		stream.WriteByte(91);
		byte[] four = new byte[] { 92, 93, 94, 95 };
		stream.Write(new ReadOnlySpan<byte>(four, 1, 2));
		stream.Write(ReadOnlySpan<byte>.Empty);
		Console.WriteLine(stream.Length + " " + stream.Position + " " + Join(data, 18, 6));

		// copying
		var target = new MemoryStream();
		stream.Position = 15;
		stream.CopyTo(target);
		Console.WriteLine(Join(target.ToArray()) + " " + stream.Position);
		stream.Position = 0;
		stream.CopyTo(target, 7);
		Console.WriteLine(target.Length + " " + Hash(target.ToArray(), (int)target.Length));
		Console.WriteLine(Thrown(() => stream.CopyTo(null!)));
		Console.WriteLine(Thrown(() => stream.CopyTo(target, 0)));
		Console.WriteLine(Thrown(() => stream.CopyTo(target, -1)));
		Console.WriteLine(Thrown(() => stream.CopyTo(new MemoryStream(data, false))));
		target.Dispose();
		Console.WriteLine(Thrown(() => stream.CopyTo(target)));

		// closing
		Console.WriteLine(stream.Closed);
		stream.Close();
		Console.WriteLine(stream.Closed);
		var disposed = new ChunkStream(data, 20, 3, false);
		using (disposed)
		{
			Console.WriteLine(disposed.CanSeek + " " + disposed.ReadByte() + " " + disposed.Closed);
		}
		Console.WriteLine(disposed.Closed + " " + disposed.Flushes);
	}

	private static void NullStream()
	{
		Section("Stream.Null");
		Stream stream = Stream.Null;
		byte[] buffer = new byte[4];
		Console.WriteLine(stream.CanRead + " " + stream.CanSeek + " " + stream.CanWrite + " " + stream.Length + " " + stream.Position);
		Console.WriteLine(stream.Read(buffer, 0, 4) + " " + stream.Read(new Span<byte>(buffer)) + " " + stream.ReadByte());

		stream.Write(buffer, 0, 4);
		stream.Write(new ReadOnlySpan<byte>(buffer));
		stream.WriteByte(1);
		stream.Flush();
		stream.SetLength(100);
		stream.Position = 50;
		Console.WriteLine(stream.Seek(10, SeekOrigin.Begin) + " " + stream.Length + " " + stream.Position);

		var target = new MemoryStream();
		stream.CopyTo(target);
		Console.WriteLine(target.Length);
		Console.WriteLine(Thrown(() => Stream.Null.ReadExactly(new byte[1], 0, 1)));

		stream.Dispose();
		Console.WriteLine(stream.CanRead + " " + stream.ReadByte() + " " + ReferenceEquals(stream, Stream.Null));
	}

	// ---- UnmanagedMemoryStream ----

	private static byte* s_memory;

	private static void UnmanagedStreams()
	{
		Section("UnmanagedMemoryStream");
		byte* memory = (byte*)NativeMemory.Alloc(32);
		s_memory = memory;
		for (int i = 0; i != 32; ++i) memory[i] = (byte)(i + 1);

		var stream = new UnmanagedMemoryStream(memory, 16);
		byte[] buffer = new byte[10];
		Console.WriteLine(stream.CanRead + " " + stream.CanSeek + " " + stream.CanWrite + " " + stream.Length + " " + stream.Capacity + " " + stream.Position);
		Console.WriteLine(stream.ReadByte() + " " + stream.Read(buffer, 1, 5) + " " + Join(buffer) + " " + stream.Position);
		Console.WriteLine(stream.Read(new Span<byte>(buffer, 0, 4)) + " " + Join(buffer) + " " + stream.Position + " " + (stream.PositionPointer - memory));
		Console.WriteLine(stream.Seek(-3, SeekOrigin.End) + " " + stream.Read(buffer, 0, 10) + " " + stream.ReadByte() + " " + stream.Read(buffer, 0, 10));
		Console.WriteLine(stream.Seek(2, SeekOrigin.Begin) + " " + stream.Seek(3, SeekOrigin.Current) + " " + stream.Seek(-1, SeekOrigin.Current) + " " + stream.ReadByte());
		Console.WriteLine(Thrown(() => stream.Seek(-1, SeekOrigin.Begin)));
		Console.WriteLine(Thrown(() => stream.Seek(-17, SeekOrigin.End)));
		Console.WriteLine(Thrown(() => stream.Seek(0, (SeekOrigin)3)));
		Console.WriteLine(Thrown(() => stream.Position = -1));

		// behind the end there is nothing to read
		Console.WriteLine(stream.Seek(100, SeekOrigin.Begin) + " " + stream.ReadByte() + " " + stream.Read(buffer, 0, 10) + " " + stream.Length);
		Console.WriteLine(Thrown(() => { byte* pointer = stream.PositionPointer; }));

		stream.PositionPointer = memory + 9;
		Console.WriteLine(stream.Position + " " + stream.ReadByte());
		Console.WriteLine(Thrown(() => stream.PositionPointer = s_memory - 1));

		// it is read only
		Console.WriteLine(Thrown(() => stream.WriteByte(1)));
		Console.WriteLine(Thrown(() => stream.Write(buffer, 0, 1)));
		Console.WriteLine(Thrown(() => stream.SetLength(4)));
		stream.Flush();

		var target = new MemoryStream();
		stream.Position = 12;
		stream.CopyTo(target);
		Console.WriteLine(Join(target.ToArray()));

		stream.Dispose();
		Console.WriteLine(stream.CanRead + " " + stream.CanSeek + " " + stream.CanWrite);
		Console.WriteLine(Thrown(() => stream.ReadByte()));
		Console.WriteLine(Thrown(() => stream.Read(buffer, 0, 1)));
		Console.WriteLine(Thrown(() => { long length = stream.Length; }));
		Console.WriteLine(Thrown(() => { long capacity = stream.Capacity; }));
		Console.WriteLine(Thrown(() => { long position = stream.Position; }));
		Console.WriteLine(Thrown(() => stream.Seek(0, SeekOrigin.Begin)));
		Console.WriteLine(Thrown(() => stream.Flush()));

		// reading and writing: the stream grows up to its capacity
		var writable = new UnmanagedMemoryStream(memory, 4, 32, FileAccess.ReadWrite);
		Console.WriteLine(writable.CanRead + " " + writable.CanWrite + " " + writable.Length + " " + writable.Capacity);
		writable.Position = 8;
		writable.WriteByte(77);
		Console.WriteLine(writable.Length + " " + writable.Position + " " + Join(new ReadOnlySpan<byte>(memory, 12).ToArray()));
		writable.Write(new byte[] { 60, 61, 62, 63 }, 1, 2);
		byte[] two = new byte[] { 64, 65 };
		writable.Write(new ReadOnlySpan<byte>(two, 0, 2));
		writable.Position = 15;
		writable.Write(new byte[] { 66 }, 0, 1);
		Console.WriteLine(writable.Length + " " + writable.Position + " " + Join(new ReadOnlySpan<byte>(memory, 18).ToArray()));

		writable.SetLength(20);
		Console.WriteLine(writable.Length + " " + writable.Position + " " + Join(new ReadOnlySpan<byte>(memory + 14, 8).ToArray()));
		Console.WriteLine(Thrown(() => writable.SetLength(33)));
		Console.WriteLine(Thrown(() => writable.SetLength(-1)));
		writable.Position = 30;
		Console.WriteLine(Thrown(() => writable.Write(new byte[3], 0, 3)));
		writable.Write(new byte[] { 1, 2 }, 0, 2);
		Console.WriteLine(Thrown(() => writable.WriteByte(1)));
		Console.WriteLine(writable.Length + " " + writable.Position + " " + writable.ReadByte());
		writable.SetLength(6);
		Console.WriteLine(writable.Length + " " + writable.Position);
		writable.Position = 0;
		Console.WriteLine(writable.Read(buffer, 0, 10) + " " + Join(buffer));

		var writeOnly = new UnmanagedMemoryStream(memory, 0, 8, FileAccess.Write);
		Console.WriteLine(writeOnly.CanRead + " " + writeOnly.CanWrite + " " + writeOnly.Length);
		Console.WriteLine(Thrown(() => writeOnly.ReadByte()));
		Console.WriteLine(Thrown(() => writeOnly.Read(buffer, 0, 1)));
		writeOnly.WriteByte(5);
		Console.WriteLine(writeOnly.Length + " " + memory[0]);

		Console.WriteLine(Thrown(() => new UnmanagedMemoryStream(null, 4)));
		Console.WriteLine(Thrown(() => new UnmanagedMemoryStream(s_memory, -1)));
		Console.WriteLine(Thrown(() => new UnmanagedMemoryStream(s_memory, 9, 8, FileAccess.Read)));
		Console.WriteLine(Thrown(() => new UnmanagedMemoryStream(s_memory, 1, -1, FileAccess.Read)));
		Console.WriteLine(Thrown(() => new UnmanagedMemoryStream(s_memory, 1, 8, (FileAccess)0)));
		Console.WriteLine(new UnmanagedMemoryStream(memory, 0).ReadByte());

		s_memory = null;
		NativeMemory.Free(memory);
	}

	// ---- BinaryWriter and BinaryReader: numbers ----

	private static void BinaryNumbers()
	{
		Section("binary numbers");
		var memory = new MemoryStream();
		byte[] bytes = new byte[] { 1, 2, 3, 4, 5 };

		var writer = new BinaryWriter(memory, Encoding.UTF8, true);
		writer.Write(true);
		writer.Write(false);
		writer.Write((byte)200);
		writer.Write((sbyte)-5);
		writer.Write((short)-12345);
		writer.Write((ushort)54321);
		writer.Write(-123456789);
		writer.Write(3000000000u);
		writer.Write(-1234567890123456789L);
		writer.Write(18000000000000000000UL);
		writer.Write(1.5f);
		writer.Write(-2.25);
		writer.Write(float.MaxValue);
		writer.Write(double.Epsilon);
		writer.Write(bytes);
		writer.Write(bytes, 1, 2);
		writer.Write(new ReadOnlySpan<byte>(bytes, 3, 2));
		Console.WriteLine(memory.Length + " " + ReferenceEquals(writer.BaseStream, memory));

		long start = memory.Length;
		writer.Write7BitEncodedInt(0);
		writer.Write7BitEncodedInt(127);
		writer.Write7BitEncodedInt(128);
		writer.Write7BitEncodedInt(16383);
		writer.Write7BitEncodedInt(16384);
		writer.Write7BitEncodedInt(int.MaxValue);
		writer.Write7BitEncodedInt(-1);
		writer.Write7BitEncodedInt64(0);
		writer.Write7BitEncodedInt64(1L << 35);
		writer.Write7BitEncodedInt64(long.MaxValue);
		writer.Write7BitEncodedInt64(-1);
		writer.Flush();

		byte[] written = memory.ToArray();
		Console.WriteLine(written.Length + " " + Hash(written, written.Length));
		Console.WriteLine(Join(written, 0, 36));
		Console.WriteLine(Join(written, (int)start, written.Length - (int)start));

		// seeking in the writer
		Console.WriteLine(writer.Seek(2, SeekOrigin.Begin) + " " + writer.Seek(1, SeekOrigin.Current) + " " + writer.Seek(0, SeekOrigin.End));
		writer.Dispose();
		Console.WriteLine(memory.CanWrite + " " + memory.Position);

		memory.Position = 0;
		var reader = new BinaryReader(memory, Encoding.UTF8, true);
		Console.WriteLine(reader.ReadBoolean() + " " + reader.ReadBoolean() + " " + reader.ReadByte() + " " + reader.ReadSByte());
		Console.WriteLine(reader.ReadInt16() + " " + reader.ReadUInt16() + " " + reader.ReadInt32() + " " + reader.ReadUInt32());
		Console.WriteLine(reader.ReadInt64() + " " + reader.ReadUInt64());
		Console.WriteLine(reader.ReadSingle() + " " + reader.ReadDouble() + " " + (reader.ReadSingle() == float.MaxValue) + " " + (reader.ReadDouble() == double.Epsilon));
		Console.WriteLine(Join(reader.ReadBytes(5)) + " " + reader.ReadByte() + " " + reader.ReadByte() + " " + Join(reader.ReadBytes(2)) + " " + reader.ReadBytes(0).Length);
		Console.WriteLine(reader.Read7BitEncodedInt() + " " + reader.Read7BitEncodedInt() + " " + reader.Read7BitEncodedInt() + " " + reader.Read7BitEncodedInt() + " " + reader.Read7BitEncodedInt() + " " + reader.Read7BitEncodedInt() + " " + reader.Read7BitEncodedInt());
		Console.WriteLine(reader.Read7BitEncodedInt64() + " " + reader.Read7BitEncodedInt64() + " " + reader.Read7BitEncodedInt64() + " " + reader.Read7BitEncodedInt64());
		Console.WriteLine(memory.Position == memory.Length);
		Console.WriteLine(ReferenceEquals(reader.BaseStream, memory));

		// blocks of bytes
		memory.Position = 4;
		byte[] buffer = new byte[6];
		Console.WriteLine(reader.Read(buffer, 1, 4) + " " + Join(buffer) + " " + reader.Read(new Span<byte>(buffer, 0, 2)) + " " + Join(buffer));
		memory.Position = memory.Length - 3;
		Console.WriteLine(reader.ReadBytes(10).Length + " " + reader.ReadBytes(10).Length + " " + reader.Read(buffer, 0, 6));

		reader.Dispose();
		Console.WriteLine(memory.CanRead);

		// a stream that hands out one byte at a time and cannot seek
		var slow = new BinaryReader(new ChunkStream(written, written.Length, 1, false));
		Console.WriteLine(slow.ReadInt16() + " " + slow.ReadInt16() + " " + slow.ReadInt16() + " " + slow.ReadUInt16() + " " + slow.ReadInt32() + " " + slow.ReadUInt32() + " " + slow.ReadInt64() + " " + slow.ReadUInt64() + " " + slow.ReadSingle() + " " + slow.ReadDouble());
		Console.WriteLine(slow.ReadBytes(20).Length + " " + slow.Read(buffer, 0, 6) + " " + slow.PeekChar());
	}

	// ---- BinaryWriter and BinaryReader: text ----

	private static void BinaryText()
	{
		Section("binary text");
		string[] strings = new string[]
		{
			"",
			"hello",
			"h\u00E9llo \u20AC",
			"\uD83D\uDE00 smile",
			new string('x', 127),
			new string('y', 128),
			new string('\u00E9', 9000),
			MixedText(3000),
		};

		var memory = new MemoryStream();
		var writer = new BinaryWriter(memory);
		long[] ends = new long[strings.Length];
		for (int i = 0; i != strings.Length; ++i)
		{
			writer.Write(strings[i]);
			ends[i] = memory.Length;
		}
		Console.WriteLine(ends[0] + " " + ends[1] + " " + ends[2] + " " + ends[3] + " " + ends[4] + " " + ends[5] + " " + ends[6] + " " + ends[7]);

		long charsStart = memory.Length;
		char[] chars = new char[] { 'a', 'b', '\u00E9', '\uD83D', '\uDE00', 'z' };
		writer.Write('A');
		writer.Write('\u00E9');
		writer.Write('\u20AC');
		writer.Write(chars);
		writer.Write(chars, 1, 2);
		writer.Write("sp\u00E4n".AsSpan());
		writer.Write(Array.Empty<char>());
		writer.Write(ReadOnlySpan<char>.Empty);
		Console.WriteLine(Thrown(() => writer.Write('\uD83D')));
		Console.WriteLine(Thrown(() => writer.Write((string)null!)));
		Console.WriteLine(Thrown(() => writer.Write((char[])null!)));
		Console.WriteLine(Thrown(() => writer.Write(chars, 4, 3)));

		byte[] written = memory.ToArray();
		Console.WriteLine(written.Length + " " + Hash(written, written.Length));
		Console.WriteLine(Join(written, 0, (int)ends[3]));
		Console.WriteLine(Join(written, (int)charsStart, written.Length - (int)charsStart));

		memory.Position = 0;
		var reader = new BinaryReader(memory);
		for (int i = 0; i != strings.Length; ++i)
		{
			string text = reader.ReadString();
			Console.WriteLine(text.Length + " " + (text == strings[i]) + " " + (text.Length <= 12 ? Show(text) : Hash(text).ToString()) + " " + memory.Position);
		}

		// single characters
		Console.WriteLine(Show(reader.PeekChar()) + " " + Show(reader.ReadChar()) + " " + Show(reader.PeekChar()) + " " + Show(reader.Read()) + " " + Show(reader.Read()) + " " + memory.Position);

		// several at a time; both halves of a surrogate pair come together
		Console.WriteLine(Show(reader.ReadChars(3)) + " " + Show(reader.ReadChars(2)) + " " + Show(reader.ReadChars(1)));
		char[] buffer = new char[8];
		Console.WriteLine(reader.Read(buffer, 1, 2) + " " + Show(buffer[1]) + " " + Show(buffer[2]) + " " + reader.Read(new Span<char>(buffer, 4, 3)) + " " + Show(buffer[4]) + Show(buffer[5]) + Show(buffer[6]));
		Console.WriteLine(Show(reader.ReadChars(10)) + " " + reader.ReadChars(10).Length + " " + reader.ReadChars(0).Length + " " + reader.Read(buffer, 0, 8) + " " + reader.Read() + " " + reader.PeekChar());
		Console.WriteLine(Thrown(() => reader.ReadChar()));
		Console.WriteLine(Thrown(() => reader.ReadChars(-1)));

		// a character that needs two chars cannot be read on its own; the stream stays in front of it
		memory.Position = ends[2] + 1;
		long before = memory.Position;
		Console.WriteLine(Thrown(() => reader.Read()) + " " + (memory.Position - before));

		// the same from a stream that hands out one byte at a time and cannot seek
		var slow = new BinaryReader(new ChunkStream(written, written.Length, 1, false));
		bool same = true;
		for (int i = 0; i != strings.Length; ++i) same &= slow.ReadString() == strings[i];
		Console.WriteLine(same + " " + Show(slow.ReadChar()) + " " + Show(slow.Read()) + " " + slow.PeekChar() + " " + Show(slow.ReadChars(4)) + " " + Show(slow.ReadChars(4)));

		// bytes that are no UTF-8 read as U+FFFD
		var broken = new BinaryReader(new MemoryStream(new byte[] { 0x41, 0xC3, 0x28, 0x42, 0xFF, 0x43, 0xE2, 0x82 }));
		Console.WriteLine(Show(broken.ReadChars(10)));

		// the end of the stream inside a character
		var cut = new BinaryReader(new MemoryStream(new byte[] { 0x41, 0xE2, 0x82 }));
		Console.WriteLine(Show(cut.Read()) + " " + cut.Read());

		// other encodings
		var ascii = new MemoryStream();
		using (var asciiWriter = new BinaryWriter(ascii, Encoding.ASCII, true))
		{
			asciiWriter.Write("plain");
			asciiWriter.Write('!');
		}
		ascii.Position = 0;
		using (var asciiReader = new BinaryReader(ascii, Encoding.ASCII))
		{
			Console.WriteLine(Show(asciiReader.ReadString()) + " " + Show(asciiReader.ReadChar()) + " " + asciiReader.Read());
		}
		Console.WriteLine(ascii.CanRead);
	}

	private static bool Throws(Action action)
	{
		try
		{
			action();
			return false;
		}
		catch (Exception)
		{
			return true;
		}
	}

	private static void BinaryErrors()
	{
		Section("binary errors");
		var closed = new MemoryStream();
		closed.Dispose();
		Console.WriteLine(Thrown(() => new BinaryReader(null!)));
		Console.WriteLine(Thrown(() => new BinaryReader(new MemoryStream(), null!)));
		Console.WriteLine(Thrown(() => new BinaryReader(closed)));
		Console.WriteLine(Thrown(() => new BinaryWriter(null!)));
		Console.WriteLine(Thrown(() => new BinaryWriter(new MemoryStream(), null!)));
		Console.WriteLine(Thrown(() => new BinaryWriter(new MemoryStream(new byte[4], false))));

		// the end of the stream
		var reader = new BinaryReader(new MemoryStream(new byte[] { 1, 2, 3 }));
		Console.WriteLine(Thrown(() => reader.ReadInt32()));
		reader.BaseStream.Position = 0;
		Console.WriteLine(Thrown(() => reader.ReadInt64()));
		reader.BaseStream.Position = 0;
		Console.WriteLine(Thrown(() => reader.ReadDouble()));
		reader.BaseStream.Position = 2;
		Console.WriteLine(Thrown(() => reader.ReadUInt16()));
		reader.BaseStream.Position = 3;
		Console.WriteLine(Thrown(() => reader.ReadByte()));
		Console.WriteLine(Thrown(() => reader.ReadSByte()));
		Console.WriteLine(Thrown(() => reader.ReadBoolean()));
		Console.WriteLine(Thrown(() => reader.ReadChar()));
		Console.WriteLine(Thrown(() => reader.ReadString()));
		Console.WriteLine(Thrown(() => reader.Read7BitEncodedInt()));
		Console.WriteLine(reader.Read() + " " + reader.PeekChar() + " " + reader.ReadBytes(4).Length + " " + reader.ReadChars(4).Length);
		Console.WriteLine(Thrown(() => reader.ReadBytes(-1)));
		Console.WriteLine(Thrown(() => reader.Read(new byte[2], 1, 2)));
		Console.WriteLine(Thrown(() => reader.Read((byte[])null!, 0, 0)));
		Console.WriteLine(Thrown(() => reader.Read(new char[2], -1, 1)));

		// a string that is longer than the stream
		var shortString = new BinaryReader(new MemoryStream(new byte[] { 5, 104, 105 }));
		Console.WriteLine(Thrown(() => shortString.ReadString()));

		// integers with too many bytes; .NET reports them as FormatException, which does not exist here
		var tooLong = new BinaryReader(new MemoryStream(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0x7F }));
		Console.WriteLine(Throws(() => tooLong.Read7BitEncodedInt()));
		var longest = new BinaryReader(new MemoryStream(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0x0F, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x01 }));
		Console.WriteLine(longest.Read7BitEncodedInt() + " " + longest.Read7BitEncodedInt64());
		var tooLong64 = new BinaryReader(new MemoryStream(new byte[] { 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x02 }));
		Console.WriteLine(Throws(() => tooLong64.Read7BitEncodedInt64()));

		// closing
		var memory = new MemoryStream(new byte[] { 65, 66, 67, 68 });
		reader = new BinaryReader(memory);
		Console.WriteLine(reader.ReadByte());
		reader.Close();
		reader.Dispose();
		Console.WriteLine(memory.CanRead);
		Console.WriteLine(Thrown(() => reader.ReadByte()));
		Console.WriteLine(Thrown(() => reader.ReadInt32()));
		Console.WriteLine(Thrown(() => reader.Read()));
		Console.WriteLine(Thrown(() => reader.PeekChar()));
		Console.WriteLine(Thrown(() => reader.ReadChars(1)));
		Console.WriteLine(Thrown(() => reader.ReadBytes(1)));
		Console.WriteLine(Thrown(() => reader.ReadString()));

		memory = new MemoryStream();
		var writer = new BinaryWriter(memory);
		writer.Write(5);
		writer.Close();
		Console.WriteLine(memory.CanWrite + " " + Join(memory.ToArray()));
		Console.WriteLine(Thrown(() => writer.Write(5)));

		// a writer that writes nowhere
		BinaryWriter.Null.Write(5);
		BinaryWriter.Null.Write("text");
		BinaryWriter.Null.Flush();
		Console.WriteLine(ReferenceEquals(BinaryWriter.Null.BaseStream, Stream.Null));
	}

	// ---- StreamWriter ----

	private static string Text(MemoryStream memory) => Show(Encoding.UTF8.GetString(memory.ToArray()));

	private static void Writers()
	{
		Section("StreamWriter");
		var memory = new MemoryStream();
		var writer = new StreamWriter(memory);
		char[] chars = new char[] { 'd', 'e', 'f' };
		Console.WriteLine(writer.AutoFlush + " " + ReferenceEquals(writer.BaseStream, memory) + " " + writer.Encoding.WebName + " " + (writer.NewLine == Environment.NewLine));
		writer.NewLine = "\n";

		writer.Write('a');
		writer.Write("bc");
		writer.Write(chars);
		writer.Write(chars, 1, 2);
		writer.Write("span".AsSpan());
		writer.Write(true);
		writer.Write(42);
		writer.Write(4000000000u);
		writer.Write(-5L);
		writer.Write(ulong.MaxValue);
		writer.Write(1.5f);
		writer.Write(-0.25);
		writer.Write((object)"obj");
		writer.Write((object)12);
		writer.Write((string?)null);
		writer.Write((object?)null);
		writer.Write((char[]?)null);
		writer.Write("");
		Console.WriteLine(memory.Length);
		writer.Flush();
		Console.WriteLine(memory.Length + " " + Text(memory));

		memory.SetLength(0);
		writer.WriteLine();
		writer.WriteLine('x');
		writer.WriteLine("line");
		writer.WriteLine(chars);
		writer.WriteLine(chars, 0, 1);
		writer.WriteLine("sp".AsSpan());
		writer.WriteLine(false);
		writer.WriteLine(7);
		writer.WriteLine(8u);
		writer.WriteLine(9L);
		writer.WriteLine(10UL);
		writer.WriteLine(2.5f);
		writer.WriteLine(3.5);
		writer.WriteLine((object)"o");
		writer.WriteLine((string?)null);
		writer.WriteLine((object?)null);
		writer.WriteLine((char[]?)null);
		writer.Flush();
		Console.WriteLine(memory.Length + " " + Text(memory));

		// other line ends
		memory.SetLength(0);
		writer.NewLine = "\r\n";
		writer.WriteLine("a");
		writer.NewLine = "";
		writer.WriteLine("b");
		writer.NewLine = null;
		Console.WriteLine(writer.NewLine == Environment.NewLine);
		writer.NewLine = "<>";
		writer.WriteLine(1);
		writer.Flush();
		Console.WriteLine(Text(memory));

		// characters that need more than one byte
		memory.SetLength(0);
		writer.Write("\u00E9\u20AC\uD83D\uDE00");
		writer.Flush();
		Console.WriteLine(Join(memory.ToArray()));

		// with AutoFlush everything is in the stream at once; the two halves of a surrogate pair find each other
		memory.SetLength(0);
		writer.AutoFlush = true;
		writer.Write("x");
		Console.WriteLine(writer.AutoFlush + " " + memory.Length);
		writer.Write('\uD83D');
		Console.WriteLine(memory.Length);
		writer.Write('\uDE00');
		Console.WriteLine(memory.Length + " " + Join(memory.ToArray()));
		writer.AutoFlush = false;
		writer.Write("y");
		Console.WriteLine(memory.Length);

		// closing writes the rest and closes the stream
		writer.Dispose();
		writer.Dispose();
		Console.WriteLine(memory.CanWrite + " " + memory.ToArray().Length);
		Console.WriteLine(Thrown(() => writer.Write('a')));
		Console.WriteLine(Thrown(() => writer.Write("abc")));
		Console.WriteLine(Thrown(() => writer.WriteLine("abc")));
		Console.WriteLine(Thrown(() => writer.Flush()));
		Console.WriteLine(Thrown(() => writer.AutoFlush = true));

		// more than the buffer holds
		memory = new MemoryStream();
		string text = MixedText(5000);
		using (var small = new StreamWriter(memory, null, 128, true))
		{
			for (int i = 0; i < text.Length; i += 37) small.Write(text.Substring(i, text.Length - i < 37 ? text.Length - i : 37));
		}
		byte[] expected = Encoding.UTF8.GetBytes(text);
		Console.WriteLine(memory.CanWrite + " " + memory.Length + " " + expected.Length + " " + (Hash(memory.ToArray(), (int)memory.Length) == Hash(expected, expected.Length)));

		memory.SetLength(0);
		using (var small = new StreamWriter(memory, null, 1, true))
		{
			for (int i = 0; i != text.Length; ++i) small.Write(text[i]);
		}
		Console.WriteLine(memory.Length + " " + (Hash(memory.ToArray(), (int)memory.Length) == Hash(expected, expected.Length)));

		memory.SetLength(0);
		using (var small = new StreamWriter(memory, null, 200, true))
		{
			small.Write(text.ToCharArray(), 0, text.Length);
			small.Write(text.AsSpan());
		}
		Console.WriteLine(memory.Length);

		// ASCII
		memory.SetLength(0);
		using (var ascii = new StreamWriter(memory, Encoding.ASCII, 128, true))
		{
			ascii.Write("a\u00E9b");
			Console.WriteLine(ascii.Encoding.WebName);
		}
		Console.WriteLine(Join(memory.ToArray()));

		var closed = new MemoryStream();
		closed.Dispose();
		Console.WriteLine(Thrown(() => new StreamWriter((Stream)null!)));
		Console.WriteLine(Thrown(() => new StreamWriter(closed)));
		Console.WriteLine(Thrown(() => new StreamWriter(new MemoryStream(), null, 0)));
		Console.WriteLine(Thrown(() => new StreamWriter((string)null!)));
		Console.WriteLine(Thrown(() => new StreamWriter("")));
		Console.WriteLine(Thrown(() => writer.Write(chars, 2, 2)));

		StreamWriter.Null.Write("nothing");
		StreamWriter.Null.Flush();
		Console.WriteLine(ReferenceEquals(StreamWriter.Null.BaseStream, Stream.Null));
	}

	// ---- StreamReader ----

	private static StreamReader Reader(string text) => new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(text)));

	private static void Readers()
	{
		Section("StreamReader");
		var memory = new MemoryStream(Encoding.UTF8.GetBytes("first\r\nsecond\rthird\n\nlast"));
		var reader = new StreamReader(memory);
		Console.WriteLine(ReferenceEquals(reader.BaseStream, memory) + " " + reader.CurrentEncoding.WebName + " " + reader.EndOfStream);
		Console.WriteLine(Show(reader.Peek()) + " " + Show(reader.Read()) + " " + Show(reader.Peek()));
		Console.WriteLine(Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + reader.EndOfStream);
		Console.WriteLine(Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + reader.EndOfStream);
		Console.WriteLine(reader.Peek() + " " + reader.Read() + " " + Show(reader.ReadToEnd()) + " " + reader.Read(new char[4], 0, 4));

		// reading again after moving the stream
		memory.Position = 7;
		reader.DiscardBufferedData();
		Console.WriteLine(Show(reader.ReadLine()) + " " + reader.EndOfStream);
		Console.WriteLine(Show(reader.ReadToEnd()) + " " + reader.EndOfStream);

		// the end of the last line
		Console.WriteLine(Show(Reader("a\n").ReadLine()));
		reader = Reader("a\n");
		Console.WriteLine(Show(reader.ReadLine()) + " " + Show(reader.ReadLine()));
		reader = Reader("a\r");
		Console.WriteLine(Show(reader.ReadLine()) + " " + Show(reader.ReadLine()));
		reader = Reader("\r\n\r\n");
		Console.WriteLine(Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()));
		reader = Reader("\n\r");
		Console.WriteLine(Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()));
		reader = Reader("");
		Console.WriteLine(Show(reader.ReadLine()) + " " + Show(reader.ReadToEnd()) + " " + reader.Peek() + " " + reader.Read() + " " + reader.EndOfStream);

		// blocks of characters
		reader = Reader("0123456789");
		char[] buffer = new char[8];
		Console.WriteLine(reader.Read(buffer, 2, 3) + " " + Show(new string(buffer, 2, 3)) + " " + reader.Read(new Span<char>(buffer, 0, 2)) + " " + Show(new string(buffer, 0, 2)));
		Console.WriteLine(reader.ReadBlock(buffer, 0, 3) + " " + Show(new string(buffer, 0, 3)) + " " + reader.ReadBlock(new Span<char>(buffer, 0, 8)) + " " + Show(new string(buffer, 0, 2)) + " " + reader.Read(buffer, 0, 8) + " " + reader.ReadBlock(buffer, 0, 8));
		Console.WriteLine(Thrown(() => reader.Read(null!, 0, 1)));
		Console.WriteLine(Thrown(() => reader.Read(buffer, -1, 1)));
		Console.WriteLine(Thrown(() => reader.Read(buffer, 4, 5)));
		Console.WriteLine(Thrown(() => reader.ReadBlock(buffer, 0, -1)));

		// characters of several bytes
		Console.WriteLine(Show(Reader("h\u00E9 \u20AC \uD83D\uDE00!").ReadToEnd()));
		reader = Reader("\u00E9\uD83D\uDE00");
		Console.WriteLine(reader.Read() + " " + reader.Peek() + " " + reader.Read() + " " + reader.Read() + " " + reader.Read());

		// the byte order mark of UTF-8 is not part of the text
		Console.WriteLine(Show(new StreamReader(new MemoryStream(new byte[] { 0xEF, 0xBB, 0xBF, 104, 105 })).ReadToEnd()));
		Console.WriteLine(Show(new StreamReader(new MemoryStream(new byte[] { 0xEF, 0xBB, 0xBF })).ReadLine()));
		Console.WriteLine(Show(new StreamReader(new ChunkStream(new byte[] { 0xEF, 0xBB, 0xBF, 104, 105 }, 5, 1, false)).ReadToEnd()));

		// bytes that are no UTF-8 read as U+FFFD
		Console.WriteLine(Show(new StreamReader(new MemoryStream(new byte[] { 0xEF, 0xBB, 0x41 })).ReadToEnd()));
		Console.WriteLine(Show(new StreamReader(new MemoryStream(new byte[] { 0x61, 0xE2, 0x82 })).ReadToEnd()));
		Console.WriteLine(Show(new StreamReader(new MemoryStream(new byte[] { 0x41, 0xC3, 0x28, 0x42, 0xFF, 0x43, 0xF0, 0x9F, 0x98, 0x41, 0xC0, 0x80 })).ReadToEnd()));
		Console.WriteLine(Show(new StreamReader(new ChunkStream(new byte[] { 0x41, 0xC3, 0x28, 0x42, 0xFF, 0x43, 0xF0, 0x9F, 0x98 }, 9, 1, false)).ReadToEnd()));

		// text that is longer than the buffer, from streams that hand out their bytes in pieces
		string text = MixedText(5000);
		byte[] bytes = Encoding.UTF8.GetBytes(text);
		Console.WriteLine(bytes.Length + " " + (new StreamReader(new MemoryStream(bytes)).ReadToEnd() == text));
		Console.WriteLine(new StreamReader(new MemoryStream(bytes), Encoding.UTF8, false, 128).ReadToEnd() == text);
		Console.WriteLine(new StreamReader(new ChunkStream(bytes, bytes.Length, 1, false), Encoding.UTF8, true, 128).ReadToEnd() == text);
		Console.WriteLine(new StreamReader(new ChunkStream(bytes, bytes.Length, 7, true), Encoding.UTF8, true, 1).ReadToEnd() == text);

		for (int size = 128; size <= 131; ++size)
		{
			reader = new StreamReader(new ChunkStream(bytes, bytes.Length, size == 130 ? 3 : 1000, false), Encoding.UTF8, true, size);
			int lines = 0;
			int characters = 0;
			uint hash = 2166136261u;
			string? line;
			while ((line = reader.ReadLine()) != null)
			{
				++lines;
				characters += line.Length;
				hash = Hash(hash, (int)Hash(line));
			}
			Console.WriteLine(lines + " " + characters + " " + hash);
		}

		reader = new StreamReader(new ChunkStream(bytes, bytes.Length, 5, false), Encoding.UTF8, true, 128);
		int total = 0;
		uint blockHash = 2166136261u;
		char[] block = new char[300];
		while (true)
		{
			int read = total % 2 == 0 ? reader.Read(block, 0, 300) : reader.Read(new Span<char>(block, 0, 77));
			if (read == 0) break;
			for (int i = 0; i != read; ++i) blockHash = Hash(blockHash, block[i]);
			total += read;
		}
		Console.WriteLine(total + " " + (blockHash == Hash(text)));

		// a line end that is split between two pieces
		reader = new StreamReader(new ChunkStream(Encoding.UTF8.GetBytes("ab\r\ncd\r"), 7, 1, false));
		Console.WriteLine(Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()));

		// ASCII
		Console.WriteLine(Show(new StreamReader(new MemoryStream(new byte[] { 0x61, 0xE9, 0x62 }), Encoding.ASCII).ReadToEnd()));

		// closing
		memory = new MemoryStream(new byte[] { 65, 66, 67 });
		reader = new StreamReader(memory);
		Console.WriteLine(Show(reader.Read()));
		reader.Close();
		reader.Dispose();
		Console.WriteLine(memory.CanRead);
		Console.WriteLine(Thrown(() => reader.Read()));
		Console.WriteLine(Thrown(() => reader.Peek()));
		Console.WriteLine(Thrown(() => reader.ReadLine()));
		Console.WriteLine(Thrown(() => reader.ReadToEnd()));
		Console.WriteLine(Thrown(() => reader.Read(new char[1], 0, 1)));
		Console.WriteLine(Thrown(() => { bool end = reader.EndOfStream; }));

		memory = new MemoryStream(new byte[] { 65, 66, 67 });
		using (var open = new StreamReader(memory, null, true, -1, true))
		{
			Console.WriteLine(Show(open.ReadToEnd()));
		}
		Console.WriteLine(memory.CanRead);

		var closed = new MemoryStream();
		closed.Dispose();
		Console.WriteLine(Thrown(() => new StreamReader((Stream)null!)));
		Console.WriteLine(Thrown(() => new StreamReader(closed)));
		Console.WriteLine(Thrown(() => new StreamReader(new MemoryStream(), Encoding.UTF8, true, 0)));
		Console.WriteLine(Thrown(() => new StreamReader((string)null!)));
		Console.WriteLine(Thrown(() => new StreamReader("")));
		Console.WriteLine(Thrown(() => new StreamReader("il2x-binaryio-missing.txt")));

		Console.WriteLine(Show(StreamReader.Null.ReadLine()) + " " + StreamReader.Null.Read() + " " + Show(StreamReader.Null.ReadToEnd()));
	}

	// ---- TextWriter and TextReader for classes that only write and read single characters ----

	private sealed class CharWriter : TextWriter
	{
		private char[] _chars = new char[16];
		private int _count;

		public bool Disposed;
		public int Flushes;

		public override Encoding Encoding => Encoding.UTF8;

		public override void Write(char value)
		{
			if (_count == _chars.Length) Array.Resize(ref _chars, _count * 2);
			_chars[_count++] = value;
		}

		public override void Flush() => ++Flushes;

		protected override void Dispose(bool disposing)
		{
			Disposed = true;
			base.Dispose(disposing);
		}

		public string Take()
		{
			string text = new string(_chars, 0, _count);
			_count = 0;
			return text;
		}
	}

	private sealed class CharReader : TextReader
	{
		private readonly string _text;
		private int _position;

		public bool Disposed;

		public CharReader(string text)
		{
			_text = text;
		}

		public override int Peek() => _position == _text.Length ? -1 : _text[_position];

		public override int Read() => _position == _text.Length ? -1 : _text[_position++];

		protected override void Dispose(bool disposing)
		{
			Disposed = true;
			base.Dispose(disposing);
		}
	}

	private sealed class Named
	{
		public override string ToString() => "named";
	}

	private static void TextDefaults()
	{
		Section("TextWriter");
		var writer = new CharWriter();
		char[] chars = new char[] { 'd', 'e', 'f' };
		Console.WriteLine(writer.NewLine == Environment.NewLine);
		writer.NewLine = "|";

		writer.Write('a');
		writer.Write("bc");
		writer.Write(chars);
		writer.Write(chars, 1, 2);
		writer.Write("span".AsSpan());
		writer.Write(true);
		writer.Write(false);
		writer.Write(-42);
		writer.Write(4000000000u);
		writer.Write(long.MinValue);
		writer.Write(ulong.MaxValue);
		writer.Write(1.5f);
		writer.Write(-0.25);
		writer.Write(new Named());
		writer.Write((object)7);
		writer.Write((string?)null);
		writer.Write((object?)null);
		writer.Write((char[]?)null);
		Console.WriteLine(Show(writer.Take()));

		writer.WriteLine();
		writer.WriteLine('x');
		writer.WriteLine("line");
		writer.WriteLine(chars);
		writer.WriteLine(chars, 0, 1);
		writer.WriteLine("sp".AsSpan());
		writer.WriteLine(true);
		writer.WriteLine(7);
		writer.WriteLine(8u);
		writer.WriteLine(9L);
		writer.WriteLine(10UL);
		writer.WriteLine(2.5f);
		writer.WriteLine(3.5);
		writer.WriteLine(new Named());
		writer.WriteLine((string?)null);
		writer.WriteLine((object?)null);
		writer.WriteLine((char[]?)null);
		Console.WriteLine(Show(writer.Take()));

		writer.NewLine = null;
		Console.WriteLine(writer.NewLine == Environment.NewLine);
		Console.WriteLine(Thrown(() => writer.Write(null!, 0, 1)));
		Console.WriteLine(Thrown(() => writer.Write(chars, -1, 1)));
		Console.WriteLine(Thrown(() => writer.Write(chars, 1, -1)));
		Console.WriteLine(Thrown(() => writer.Write(chars, 2, 2)));

		Console.WriteLine(writer.Disposed + " " + writer.Flushes);
		writer.Flush();
		writer.Close();
		Console.WriteLine(writer.Disposed + " " + writer.Flushes);
		using (var other = new CharWriter())
		{
			writer = other;
		}
		Console.WriteLine(writer.Disposed);

		TextWriter.Null.Write('a');
		TextWriter.Null.Write("text");
		TextWriter.Null.WriteLine(5);
		TextWriter.Null.Flush();
		TextWriter.Null.Dispose();
		TextWriter.Null.WriteLine("still there");

		Section("TextReader");
		var reader = new CharReader("one\r\ntwo\rthree\n\nfour");
		Console.WriteLine(Show(reader.Peek()) + " " + Show(reader.Read()));
		Console.WriteLine(Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()));

		reader = new CharReader("0123456789");
		char[] buffer = new char[8];
		Console.WriteLine(reader.Read(buffer, 1, 3) + " " + Show(new string(buffer, 1, 3)) + " " + reader.Read(new Span<char>(buffer, 0, 2)) + " " + Show(new string(buffer, 0, 2)));
		Console.WriteLine(reader.ReadBlock(buffer, 0, 2) + " " + reader.ReadBlock(new Span<char>(buffer, 2, 2)) + " " + Show(new string(buffer, 0, 4)) + " " + Show(reader.ReadToEnd()) + " " + Show(reader.ReadToEnd()));
		Console.WriteLine(reader.Read(buffer, 0, 8) + " " + reader.ReadBlock(buffer, 0, 8) + " " + reader.Read() + " " + reader.Peek() + " " + Show(reader.ReadLine()));
		Console.WriteLine(Thrown(() => reader.Read(null!, 0, 1)));
		Console.WriteLine(Thrown(() => reader.Read(buffer, -1, 1)));
		Console.WriteLine(Thrown(() => reader.Read(buffer, 0, 9)));

		string text = MixedText(9000);
		Console.WriteLine(new CharReader(text).ReadToEnd() == text);

		Console.WriteLine(reader.Disposed);
		reader.Close();
		Console.WriteLine(reader.Disposed);

		Console.WriteLine(TextReader.Null.Read() + " " + TextReader.Null.Peek() + " " + Show(TextReader.Null.ReadLine()) + " " + Show(TextReader.Null.ReadToEnd()) + " " + TextReader.Null.Read(buffer, 0, 8) + " " + TextReader.Null.ReadBlock(buffer, 0, 8));
	}

	private static void StringReaders()
	{
		Section("StringReader");
		var reader = new StringReader("one\ntwo\r\nthree\rfour");
		Console.WriteLine(Show(reader.Peek()) + " " + Show(reader.Read()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()));

		char[] buffer = new char[8];
		Console.WriteLine(reader.Read(buffer, 1, 2) + " " + Show(new string(buffer, 1, 2)) + " " + reader.Read(new Span<char>(buffer, 0, 1)) + " " + Show(buffer[0]) + " " + reader.ReadBlock(buffer, 0, 8) + " " + Show(buffer[0]));
		Console.WriteLine(reader.Peek() + " " + reader.Read() + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadToEnd()) + " " + reader.Read(buffer, 0, 8));

		reader = new StringReader("rest of it\n");
		Console.WriteLine(Show(reader.Read()) + " " + Show(reader.ReadToEnd()) + " " + Show(reader.ReadLine()));
		reader = new StringReader("a\n\nb\r");
		Console.WriteLine(Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()));
		Console.WriteLine(Thrown(() => reader.Read(null!, 0, 1)));
		Console.WriteLine(Thrown(() => reader.Read(buffer, 7, 2)));

		reader.Dispose();
		Console.WriteLine(Thrown(() => reader.Read()));
		Console.WriteLine(Thrown(() => reader.Peek()));
		Console.WriteLine(Thrown(() => reader.ReadLine()));
		Console.WriteLine(Thrown(() => reader.ReadToEnd()));
		Console.WriteLine(Thrown(() => new StringReader(null!)));
	}

	// ---- Path: what is the same on every system once '\' is shown as '/' ----

	private static string P(string? path)
	{
		if (path == null) return "null";

		char[] chars = path.ToCharArray();
		for (int i = 0; i != chars.Length; ++i)
		{
			if (chars[i] == '\\') chars[i] = '/';
		}
		return "'" + new string(chars) + "'";
	}

	private static void Paths()
	{
		Section("Path");
		Console.WriteLine(Path.AltDirectorySeparatorChar + " " + (Path.DirectorySeparatorChar == '/' || Path.DirectorySeparatorChar == '\\'));

		Console.WriteLine(P(Path.Combine("a", "b")) + " " + P(Path.Combine("a/", "b")) + " " + P(Path.Combine("a", "")) + " " + P(Path.Combine("", "b")) + " " + P(Path.Combine("", "")) + " " + P(Path.Combine("a", "/b")));
		Console.WriteLine(P(Path.Combine("a", "b", "c")) + " " + P(Path.Combine("a", "/b", "c")) + " " + P(Path.Combine("a", "b", "c", "d")) + " " + P(Path.Combine("a", "", "", "d")) + " " + P(Path.Combine("a", "b", "c", "d", "e")) + " " + P(Path.Combine(new string[0])) + " " + P(Path.Combine(new string[] { "only" })));
		Console.WriteLine(Thrown(() => Path.Combine(null!, "a")));
		Console.WriteLine(Thrown(() => Path.Combine("a", null!)));
		Console.WriteLine(Thrown(() => Path.Combine("a", "b", null!)));
		Console.WriteLine(Thrown(() => Path.Combine((string[])null!)));

		Console.WriteLine(P(Path.Join("a", "b")) + " " + P(Path.Join("a/", "b")) + " " + P(Path.Join("a", "/b")) + " " + P(Path.Join("a/", "/b")) + " " + P(Path.Join(null, "b")) + " " + P(Path.Join("a", null)) + " " + P(Path.Join("", "")));
		Console.WriteLine(P(Path.Join("a", "b", "c")) + " " + P(Path.Join("a", "", "c")) + " " + P(Path.Join("a", "b", "c", "d")) + " " + P(Path.Join("a", "b", "c", "d", "e")) + " " + P(Path.Join("a".AsSpan(), "b".AsSpan())) + " " + P(Path.Join("a".AsSpan(), "b".AsSpan(), "c/".AsSpan())));

		Console.WriteLine(P(Path.GetFileName("dir/file.txt")) + " " + P(Path.GetFileName("file")) + " " + P(Path.GetFileName("dir/")) + " " + P(Path.GetFileName("")) + " " + P(Path.GetFileName(null)) + " " + P(Path.GetFileName("/a/b/c.d.e")) + " " + P(Path.GetFileName("dir/file.txt".AsSpan()).ToString()));
		Console.WriteLine(P(Path.GetFileNameWithoutExtension("dir/file.tar.gz")) + " " + P(Path.GetFileNameWithoutExtension(".hidden")) + " " + P(Path.GetFileNameWithoutExtension("noext")) + " " + P(Path.GetFileNameWithoutExtension("dir.x/")) + " " + P(Path.GetFileNameWithoutExtension(null)) + " " + P(Path.GetFileNameWithoutExtension("a/b.c".AsSpan()).ToString()));
		Console.WriteLine(P(Path.GetExtension("a/b.txt")) + " " + P(Path.GetExtension("a.b/c")) + " " + P(Path.GetExtension("file.")) + " " + P(Path.GetExtension(".hidden")) + " " + P(Path.GetExtension("a.tar.gz")) + " " + P(Path.GetExtension("")) + " " + P(Path.GetExtension(null)) + " " + P(Path.GetExtension("x.y".AsSpan()).ToString()));
		Console.WriteLine(P(Path.GetDirectoryName("a/b/c.txt")) + " " + P(Path.GetDirectoryName("a")) + " " + P(Path.GetDirectoryName("a/")) + " " + P(Path.GetDirectoryName("a//b")) + " " + P(Path.GetDirectoryName("/a")) + " " + P(Path.GetDirectoryName("/")) + " " + P(Path.GetDirectoryName("")) + " " + P(Path.GetDirectoryName(null)) + " " + P(Path.GetDirectoryName("a/b/c".AsSpan()).ToString()));
		Console.WriteLine(P(Path.ChangeExtension("a/b.txt", ".bin")) + " " + P(Path.ChangeExtension("a/b.txt", "bin")) + " " + P(Path.ChangeExtension("a/b.txt", null)) + " " + P(Path.ChangeExtension("a/b.txt", "")) + " " + P(Path.ChangeExtension("a/b", "x")) + " " + P(Path.ChangeExtension("a.b/c", "x")) + " " + P(Path.ChangeExtension(null, "x")) + " " + P(Path.ChangeExtension("", "x")));
		Console.WriteLine(Path.HasExtension("a.b") + " " + Path.HasExtension("a.") + " " + Path.HasExtension("a.b/c") + " " + Path.HasExtension(".a") + " " + Path.HasExtension((string?)null) + " " + Path.HasExtension("a.b".AsSpan()));
		Console.WriteLine(Path.IsPathRooted("/a") + " " + Path.IsPathRooted("a/b") + " " + Path.IsPathRooted("") + " " + Path.IsPathRooted((string?)null) + " " + Path.IsPathRooted("/".AsSpan()));
		Console.WriteLine(P(Path.GetPathRoot("/a/b")) + " " + P(Path.GetPathRoot("a/b")) + " " + P(Path.GetPathRoot("")) + " " + P(Path.GetPathRoot(null)));
		Console.WriteLine(Path.EndsInDirectorySeparator("a/") + " " + Path.EndsInDirectorySeparator("a") + " " + Path.EndsInDirectorySeparator("") + " " + Path.EndsInDirectorySeparator("a/".AsSpan()) + " " + P(Path.TrimEndingDirectorySeparator("a/b/")) + " " + P(Path.TrimEndingDirectorySeparator("a/b")) + " " + P(Path.TrimEndingDirectorySeparator("/")) + " " + P(Path.TrimEndingDirectorySeparator("a/".AsSpan()).ToString()));

		char[] invalid = Path.GetInvalidFileNameChars();
		bool hasNull = false;
		bool hasSlash = false;
		for (int i = 0; i != invalid.Length; ++i)
		{
			hasNull |= invalid[i] == '\0';
			hasSlash |= invalid[i] == '/';
		}
		Console.WriteLine(hasNull + " " + hasSlash + " " + (Path.GetInvalidPathChars().Length > 0) + " " + !ReferenceEquals(invalid, Path.GetInvalidFileNameChars()));
	}

	// ---- Path: what depends on the system, compared with what that system does ----

	private static int s_mismatches;

	private static void Expect(string what, string? actual, string? expected)
	{
		if (actual == expected) return;

		++s_mismatches;
		Console.WriteLine("mismatch: " + what + " is " + Show(actual) + " instead of " + Show(expected));
	}

	private static void Expect(string what, bool actual, bool expected) => Expect(what, actual ? "true" : "false", expected ? "true" : "false");

	private static void PlatformPaths()
	{
		Section("Path of the system");
		if (Path.DirectorySeparatorChar == '\\')
		{
			Expect("PathSeparator", Path.PathSeparator.ToString(), ";");
			Expect("VolumeSeparatorChar", Path.VolumeSeparatorChar.ToString(), ":");

			Expect("Combine 1", Path.Combine("a", "b"), "a\\b");
			Expect("Combine 2", Path.Combine("C:\\x", "y"), "C:\\x\\y");
			Expect("Combine 3", Path.Combine("C:\\x\\", "y"), "C:\\x\\y");
			Expect("Combine 4", Path.Combine("a", "C:\\b"), "C:\\b");
			Expect("Combine 5", Path.Combine("a", "C:b"), "C:b");
			Expect("Combine 6", Path.Combine("C:", "b"), "C:\\b");
			Expect("Combine 7", Path.Combine("a", "\\b"), "\\b");
			Expect("Combine 8", Path.Combine("a/", "b", "c"), "a/b\\c");
			Expect("Join 1", Path.Join("a", "b"), "a\\b");
			Expect("Join 2", Path.Join("a\\", "b"), "a\\b");
			Expect("Join 3", Path.Join("a", "\\b"), "a\\b");

			Expect("GetFileName 1", Path.GetFileName("C:\\dir\\file.txt"), "file.txt");
			Expect("GetFileName 2", Path.GetFileName("C:file"), "file");
			Expect("GetFileName 3", Path.GetFileName("a\\b/c"), "c");
			Expect("GetFileName 4", Path.GetFileName("\\\\server\\share\\x.y"), "x.y");
			Expect("GetFileNameWithoutExtension", Path.GetFileNameWithoutExtension("C:\\dir.e\\file.txt"), "file");
			Expect("GetExtension 1", Path.GetExtension("a.b\\c"), "");
			Expect("GetExtension 2", Path.GetExtension("C:\\a\\b.cd"), ".cd");
			Expect("ChangeExtension", Path.ChangeExtension("C:\\a.b\\c", "d"), "C:\\a.b\\c.d");

			Expect("GetDirectoryName 1", Path.GetDirectoryName("C:\\dir\\file.txt"), "C:\\dir");
			Expect("GetDirectoryName 2", Path.GetDirectoryName("C:\\dir"), "C:\\");
			Expect("GetDirectoryName 3", Path.GetDirectoryName("C:\\"), null);
			Expect("GetDirectoryName 4", Path.GetDirectoryName("C:/a/b"), "C:\\a");
			Expect("GetDirectoryName 5", Path.GetDirectoryName("\\\\server\\share\\dir"), "\\\\server\\share");
			Expect("GetDirectoryName 6", Path.GetDirectoryName("\\\\server\\share"), null);
			Expect("GetDirectoryName 7", Path.GetDirectoryName("a/b/c"), "a\\b");
			Expect("GetDirectoryName 8", Path.GetDirectoryName("a\\\\b//c"), "a\\b");
			Expect("GetDirectoryName 9", Path.GetDirectoryName("C:a"), "C:");
			Expect("GetDirectoryName 10", Path.GetDirectoryName("C:"), null);
			Expect("GetDirectoryName 11", Path.GetDirectoryName("\\a"), "\\");
			Expect("GetDirectoryName 12", Path.GetDirectoryName(" "), null);
			Expect("GetDirectoryName span", Path.GetDirectoryName("a/b//c".AsSpan()).ToString(), "a/b");

			Expect("GetPathRoot 1", Path.GetPathRoot("C:\\dir"), "C:\\");
			Expect("GetPathRoot 2", Path.GetPathRoot("C:dir"), "C:");
			Expect("GetPathRoot 3", Path.GetPathRoot("\\\\server\\share\\x"), "\\\\server\\share");
			Expect("GetPathRoot 4", Path.GetPathRoot("\\dir"), "\\");
			Expect("GetPathRoot 5", Path.GetPathRoot("/a/b"), "\\");
			Expect("GetPathRoot 6", Path.GetPathRoot("c:/a"), "c:\\");
			Expect("GetPathRoot 7", Path.GetPathRoot("dir\\x"), "");
			Expect("GetPathRoot 8", Path.GetPathRoot("\\\\?\\C:\\a"), "\\\\?\\C:\\");
			Expect("GetPathRoot 9", Path.GetPathRoot("\\\\.\\pipe\\x"), "\\\\.\\pipe\\");
			Expect("GetPathRoot 10", Path.GetPathRoot("\\\\?\\UNC\\server\\share\\x"), "\\\\?\\UNC\\server\\share");

			Expect("IsPathRooted 1", Path.IsPathRooted("C:\\a"), true);
			Expect("IsPathRooted 2", Path.IsPathRooted("C:a"), true);
			Expect("IsPathRooted 3", Path.IsPathRooted("\\a"), true);
			Expect("IsPathRooted 4", Path.IsPathRooted("a\\b"), false);
			Expect("IsPathRooted 5", Path.IsPathRooted("1:a"), false);
			Expect("IsPathFullyQualified 1", Path.IsPathFullyQualified("C:\\a"), true);
			Expect("IsPathFullyQualified 2", Path.IsPathFullyQualified("C:a"), false);
			Expect("IsPathFullyQualified 3", Path.IsPathFullyQualified("\\a"), false);
			Expect("IsPathFullyQualified 4", Path.IsPathFullyQualified("\\\\server\\share"), true);
			Expect("IsPathFullyQualified 5", Path.IsPathFullyQualified("/a"), false);
			Expect("IsPathFullyQualified 6", Path.IsPathFullyQualified("a"), false);

			Expect("EndsInDirectorySeparator", Path.EndsInDirectorySeparator("a\\"), true);
			Expect("TrimEndingDirectorySeparator 1", Path.TrimEndingDirectorySeparator("C:\\"), "C:\\");
			Expect("TrimEndingDirectorySeparator 2", Path.TrimEndingDirectorySeparator("C:\\a\\"), "C:\\a");
			Expect("TrimEndingDirectorySeparator 3", Path.TrimEndingDirectorySeparator("a/"), "a");

			Expect("GetInvalidFileNameChars", Path.GetInvalidFileNameChars().Length.ToString(), "41");
			Expect("GetInvalidPathChars", Path.GetInvalidPathChars().Length.ToString(), "33");
			Expect("HasExtension", Path.HasExtension("a.b\\c"), false);
		}
		else
		{
			Expect("PathSeparator", Path.PathSeparator.ToString(), ":");
			Expect("VolumeSeparatorChar", Path.VolumeSeparatorChar.ToString(), "/");

			Expect("Combine 1", Path.Combine("a", "b"), "a/b");
			Expect("Combine 2", Path.Combine("a", "C:\\b"), "a/C:\\b");
			Expect("Combine 3", Path.Combine("a", "\\b"), "a/\\b");
			Expect("Join", Path.Join("a", "b"), "a/b");

			Expect("GetFileName 1", Path.GetFileName("a\\b"), "a\\b");
			Expect("GetFileName 2", Path.GetFileName("C:file"), "C:file");
			Expect("GetExtension", Path.GetExtension("a.b\\c"), ".b\\c");

			Expect("GetDirectoryName 1", Path.GetDirectoryName("/a"), "/");
			Expect("GetDirectoryName 2", Path.GetDirectoryName("/"), null);
			Expect("GetDirectoryName 3", Path.GetDirectoryName("a//b"), "a");
			Expect("GetDirectoryName 4", Path.GetDirectoryName("/a/b/c"), "/a/b");
			Expect("GetPathRoot 1", Path.GetPathRoot("/a/b"), "/");
			Expect("GetPathRoot 2", Path.GetPathRoot("C:\\a"), "");

			Expect("IsPathRooted 1", Path.IsPathRooted("C:\\a"), false);
			Expect("IsPathRooted 2", Path.IsPathRooted("\\a"), false);
			Expect("IsPathFullyQualified 1", Path.IsPathFullyQualified("/a"), true);
			Expect("IsPathFullyQualified 2", Path.IsPathFullyQualified("a"), false);

			Expect("EndsInDirectorySeparator", Path.EndsInDirectorySeparator("a\\"), false);
			Expect("TrimEndingDirectorySeparator", Path.TrimEndingDirectorySeparator("/"), "/");
			Expect("GetInvalidFileNameChars", Path.GetInvalidFileNameChars().Length.ToString(), "2");
			Expect("GetInvalidPathChars", Path.GetInvalidPathChars().Length.ToString(), "1");
		}
		Console.WriteLine(s_mismatches + " mismatches");
	}

	// ---- files ----

	private static string Lines(string[] lines)
	{
		string text = lines.Length.ToString() + ":";
		for (int i = 0; i != lines.Length; ++i) text += " " + Show(lines[i]);
		return text;
	}

	private static void Files()
	{
		Section("File");
		File.WriteAllText(TextName, "alpha\nbeta\r\ngamma");
		Console.WriteLine(File.Exists(TextName) + " " + File.ReadAllBytes(TextName).Length + " " + Show(File.ReadAllText(TextName)));
		Console.WriteLine(Lines(File.ReadAllLines(TextName)));

		File.AppendAllText(TextName, "\ndelta");
		File.AppendAllText(TextName, null);
		Console.WriteLine(Lines(File.ReadAllLines(TextName)));

		// lines end with Environment.NewLine, which is not the same everywhere
		File.WriteAllLines(TextName, new string[] { "one", "two", "", " four " });
		Console.WriteLine(Lines(File.ReadAllLines(TextName)));
		var list = new List<string>();
		list.Add("from");
		list.Add("a list");
		File.WriteAllLines(TextName, list);
		Console.WriteLine(Lines(File.ReadAllLines(TextName)));
		File.WriteAllLines(TextName, new string[0]);
		Console.WriteLine(File.ReadAllBytes(TextName).Length + " " + Lines(File.ReadAllLines(TextName)) + " " + Show(File.ReadAllText(TextName)));

		File.WriteAllText(TextName, null);
		Console.WriteLine(File.Exists(TextName) + " " + File.ReadAllBytes(TextName).Length);
		File.AppendAllText(TextName, "appended");
		Console.WriteLine(Show(File.ReadAllText(TextName)));

		// UTF-8, without a byte order mark; one in the file is not part of the text
		File.WriteAllText(TextName, "h\u00E9 \u20AC \uD83D\uDE00");
		Console.WriteLine(Join(File.ReadAllBytes(TextName)) + " " + Show(File.ReadAllText(TextName)));
		File.WriteAllBytes(TextName, new byte[] { 0xEF, 0xBB, 0xBF, 104, 105, 10, 33 });
		Console.WriteLine(Show(File.ReadAllText(TextName)) + " " + Lines(File.ReadAllLines(TextName)));

		string text = MixedText(20000);
		File.WriteAllText(TextName, text);
		Console.WriteLine(File.ReadAllBytes(TextName).Length + " " + (File.ReadAllText(TextName) == text) + " " + File.ReadAllLines(TextName).Length);

		// readers and writers for files
		using (StreamWriter writer = File.CreateText(TextName))
		{
			writer.NewLine = "\n";
			writer.WriteLine("created");
			writer.Write(12);
		}
		using (StreamWriter writer = File.AppendText(TextName))
		{
			writer.Write('!');
		}
		using (var writer = new StreamWriter(TextName, true))
		{
			writer.Write("\nappended");
		}
		using (StreamReader reader = File.OpenText(TextName))
		{
			Console.WriteLine(Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + Show(reader.ReadLine()) + " " + reader.EndOfStream);
		}
		using (var writer = new StreamWriter(TextName))
		{
			writer.Write("replaced");
		}
		using (var reader = new StreamReader(TextName))
		{
			Console.WriteLine(Show(reader.ReadToEnd()) + " " + reader.BaseStream.CanRead);
		}
		using (var writer = new StreamWriter(TextName, false, Encoding.ASCII, 256))
		{
			writer.Write("ascii");
		}
		using (var reader = new StreamReader(TextName, Encoding.ASCII, false, 256))
		{
			Console.WriteLine(Show(reader.ReadToEnd()));
		}

		// binary data
		using (var writer = new BinaryWriter(File.Create(DataName)))
		{
			writer.Write(123456);
			writer.Write("text \u20AC");
			writer.Write(2.5);
			for (int i = 0; i != 5000; ++i) writer.Write((short)(i * 3));
		}
		Console.WriteLine(File.ReadAllBytes(DataName).Length);
		using (var reader = new BinaryReader(File.OpenRead(DataName)))
		{
			Console.WriteLine(reader.ReadInt32() + " " + Show(reader.ReadString()) + " " + reader.ReadDouble() + " " + reader.BaseStream.Position);
			int sum = 0;
			for (int i = 0; i != 5000; ++i) sum += reader.ReadInt16();
			Console.WriteLine(sum + " " + reader.PeekChar() + " " + reader.Read() + " " + reader.ReadBytes(4).Length);
			Console.WriteLine(Thrown(() => reader.ReadByte()));
		}

		using (FileStream stream = File.Open(DataName, FileMode.Open))
		{
			Console.WriteLine(stream.CanRead + " " + stream.CanWrite + " " + stream.Length);
			var target = new MemoryStream();
			stream.CopyTo(target);
			Console.WriteLine(target.Length + " " + Hash(target.GetBuffer(), (int)target.Length));

			stream.Position = 0;
			byte[] head = new byte[4];
			stream.ReadExactly(new Span<byte>(head));
			Console.WriteLine(Join(head) + " " + stream.Read(new Span<byte>(head, 0, 2)) + " " + Join(head));
			stream.Position = 0;
			byte[] start = new byte[] { 9, 8, 7 };
			stream.Write(new ReadOnlySpan<byte>(start));
		}
		using (FileStream stream = File.Open(DataName, FileMode.Open, FileAccess.Read))
		{
			Console.WriteLine(stream.CanRead + " " + stream.CanWrite + " " + stream.ReadByte() + " " + stream.ReadByte() + " " + stream.ReadByte() + " " + stream.ReadByte());
		}
		using (FileStream stream = File.Open(DataName, FileMode.Append, FileAccess.Write, FileShare.Read))
		{
			Console.WriteLine(stream.CanRead + " " + stream.CanWrite + " " + stream.Position);
		}

		// a stream over the bytes of a file in native memory
		byte[] bytes = File.ReadAllBytes(DataName);
		fixed (byte* pointer = bytes)
		{
			using (var reader = new BinaryReader(new UnmanagedMemoryStream(pointer, bytes.Length)))
			{
				Console.WriteLine(reader.ReadInt32() + " " + Show(reader.ReadString()) + " " + reader.ReadDouble() + " " + reader.ReadInt16() + " " + reader.ReadInt16());
			}
		}

		Console.WriteLine(Thrown(() => File.ReadAllText("il2x-binaryio-missing.txt")));
		Console.WriteLine(Thrown(() => File.ReadAllLines("il2x-binaryio-missing.txt")));
		Console.WriteLine(Thrown(() => File.OpenText("il2x-binaryio-missing.txt")));
		Console.WriteLine(Thrown(() => File.ReadAllText("")));
		Console.WriteLine(Thrown(() => File.ReadAllText(null!)));
		Console.WriteLine(Thrown(() => File.ReadAllLines(null!)));
		Console.WriteLine(Thrown(() => File.WriteAllText(null!, "x")));
		Console.WriteLine(Thrown(() => File.WriteAllLines(TextName, (string[])null!)));
		Console.WriteLine(Thrown(() => File.AppendAllText("", "x")));
		Console.WriteLine(Thrown(() => File.ReadAllText(TextName, null!)));
	}
}
