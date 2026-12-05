using System;
using System.IO;

// Files: FileStream reading, writing and seeking through its buffer, the file modes, File and BinaryWriter.
// The files are created in the current directory, which the test runner sets to the directory of the program.
internal static class Program
{
	private const string Name = "il2x-fileio-test.bin";
	private const string Other = "il2x-fileio-other.bin";
	private const int Size = 10000;

	private static int Main()
	{
		File.Delete(Name);
		File.Delete(Other);

		WriteBytes();
		ReadBytes();
		Blocks();
		Seeking();
		ReadAndWrite();
		Modes();
		Append();
		ChangeLength();
		BufferSizes();
		Errors();
		Writer();
		Files();
		UnicodeName();

		File.Delete(Name);
		File.Delete(Other);
		Console.WriteLine(File.Exists(Name) || File.Exists(Other) ? "files left behind" : "done");
		return 0;
	}

	private static byte Pattern(int index) => (byte)(index * 7 + (index >> 8));

	private static uint Hash(uint hash, int value) => (hash ^ (uint)value) * 16777619u;

	/// <summary>Runs the action and names the exception it throws.</summary>
	private static string Thrown(Action action)
	{
		try
		{
			action();
			return "nothing";
		}
		catch (FileNotFoundException) { return "FileNotFoundException"; }
		catch (DirectoryNotFoundException) { return "DirectoryNotFoundException"; }
		catch (EndOfStreamException) { return "EndOfStreamException"; }
		catch (IOException) { return "IOException"; }
		catch (ObjectDisposedException) { return "ObjectDisposedException"; }
		catch (NotSupportedException) { return "NotSupportedException"; }
		catch (ArgumentNullException) { return "ArgumentNullException"; }
		catch (ArgumentOutOfRangeException) { return "ArgumentOutOfRangeException"; }
		catch (ArgumentException) { return "ArgumentException"; }
		catch (UnauthorizedAccessException) { return "UnauthorizedAccessException"; }
		catch (Exception) { return "Exception"; }
	}

	private static void Section(string name)
	{
		Console.WriteLine();
		Console.WriteLine("== " + name);
	}

	// ---- one byte at a time, across several buffers ----

	private static void WriteBytes()
	{
		Section("write bytes");
		using (var file = new FileStream(Name, FileMode.Create, FileAccess.Write))
		{
			Console.WriteLine(file.CanRead);
			Console.WriteLine(file.CanWrite);
			Console.WriteLine(file.CanSeek);
			Console.WriteLine(file.Position);

			for (int i = 0; i != Size; ++i) file.WriteByte(Pattern(i));

			Console.WriteLine(file.Position);
			Console.WriteLine(file.Length);
		}
		Console.WriteLine(File.Exists(Name));
	}

	private static void ReadBytes()
	{
		Section("read bytes");
		using (var file = new FileStream(Name, FileMode.Open, FileAccess.Read))
		{
			Console.WriteLine(file.CanRead);
			Console.WriteLine(file.CanWrite);
			Console.WriteLine(file.Length);

			int count = 0;
			int wrong = 0;
			uint hash = 2166136261u;
			int value;
			while ((value = file.ReadByte()) >= 0)
			{
				if (value != Pattern(count)) ++wrong;
				hash = Hash(hash, value);
				++count;
			}

			Console.WriteLine(count);
			Console.WriteLine(wrong);
			Console.WriteLine(hash);
			Console.WriteLine(file.Position);
			Console.WriteLine(file.ReadByte());
		}
	}

	// ---- blocks smaller and larger than the buffer ----

	private static void Blocks()
	{
		Section("blocks");
		int[] sizes = { 1, 100, 0, 4095, 4096, 4097, 3, 10000, 1 };
		byte[] data = new byte[10000];
		int total = 0;

		using (var file = new FileStream(Name, FileMode.Create, FileAccess.Write))
		{
			for (int i = 0; i != sizes.Length; ++i)
			{
				int size = sizes[i];
				for (int j = 0; j != size; ++j) data[j] = Pattern(total + j);

				// alternate between writing from the start and from the middle of the array
				if ((i & 1) == 0)
				{
					file.Write(data, 0, size);
				}
				else
				{
					Array.Copy(data, 0, data, data.Length - size, size);
					file.Write(data, data.Length - size, size);
				}
				total += size;
			}
			Console.WriteLine(file.Position);
		}
		Console.WriteLine(total);

		int[] chunks = { 1, 13, 5000, 4096, 100000 };
		for (int i = 0; i != chunks.Length; ++i)
		{
			byte[] chunk = new byte[chunks[i] + 2];
			int position = 0;
			int wrong = 0;
			using (var file = new FileStream(Name, FileMode.Open, FileAccess.Read))
			{
				int read;
				while ((read = file.Read(chunk, 1, chunks[i])) != 0)
				{
					for (int j = 0; j != read; ++j)
					{
						if (chunk[j + 1] != Pattern(position + j)) ++wrong;
					}
					position += read;
				}
				Console.WriteLine(file.Read(chunk, 0, 0));
			}

			// the bytes around the range that was read into stay untouched
			Console.WriteLine(position + " " + wrong + " " + chunk[0] + " " + chunk[chunk.Length - 1]);
		}
	}

	// ---- positions ----

	private static void Seeking()
	{
		Section("seeking");
		using (var file = new FileStream(Name, FileMode.Create, FileAccess.Write))
		{
			for (int i = 0; i != Size; ++i) file.WriteByte(Pattern(i));
		}

		using (var file = new FileStream(Name, FileMode.Open, FileAccess.Read))
		{
			Console.WriteLine(file.Seek(5000, SeekOrigin.Begin));
			Console.WriteLine(file.ReadByte() == Pattern(5000));
			Console.WriteLine(file.Seek(-1, SeekOrigin.Current));
			Console.WriteLine(file.ReadByte() == Pattern(5000));

			// inside and outside the data that was read ahead
			Console.WriteLine(file.Seek(10, SeekOrigin.Current));
			Console.WriteLine(file.ReadByte() == Pattern(5011));
			Console.WriteLine(file.Seek(-4000, SeekOrigin.Current));
			Console.WriteLine(file.ReadByte() == Pattern(1012));
			Console.WriteLine(file.Position);

			Console.WriteLine(file.Seek(-1, SeekOrigin.End));
			Console.WriteLine(file.ReadByte() == Pattern(Size - 1));
			Console.WriteLine(file.ReadByte());
			Console.WriteLine(file.Position);

			file.Position = 123;
			Console.WriteLine(file.Position);
			Console.WriteLine(file.ReadByte() == Pattern(123));

			// past the end there is nothing to read
			Console.WriteLine(file.Seek(5, SeekOrigin.End));
			Console.WriteLine(file.ReadByte());
			Console.WriteLine(file.Length);

			Console.WriteLine(Thrown(() => file.Seek(-1, SeekOrigin.Begin)));
			Console.WriteLine(Thrown(() => file.Seek(-20000, SeekOrigin.Current)));
			Console.WriteLine(Thrown(() => file.Position = -1));
			Console.WriteLine(Thrown(() => file.Seek(0, (SeekOrigin)3)));
			Console.WriteLine(file.Position);
		}
	}

	// ---- reading and writing the same stream ----

	private static void ReadAndWrite()
	{
		Section("read and write");
		using (var file = new FileStream(Name, FileMode.Open, FileAccess.ReadWrite))
		{
			Console.WriteLine(file.CanRead);
			Console.WriteLine(file.CanWrite);

			// overwrite in the middle of data that was read ahead
			for (int i = 0; i != 10; ++i) file.ReadByte();
			file.WriteByte(1);
			file.WriteByte(2);
			file.WriteByte(3);
			Console.WriteLine(file.Position);
			Console.WriteLine(file.ReadByte() == Pattern(13));
			Console.WriteLine(file.Position);

			// the length counts data that is not written yet
			file.Seek(0, SeekOrigin.End);
			file.WriteByte(4);
			Console.WriteLine(file.Length);
			Console.WriteLine(file.Position);

			// writing behind the end fills the gap with zeros
			file.Seek(Size + 10, SeekOrigin.Begin);
			file.WriteByte(0xAA);
			Console.WriteLine(file.Length);
			file.Flush();

			file.Position = 9;
			Console.WriteLine(file.ReadByte() == Pattern(9));
			Console.WriteLine(file.ReadByte());
			Console.WriteLine(file.ReadByte());
			Console.WriteLine(file.ReadByte());
			Console.WriteLine(file.ReadByte() == Pattern(13));

			file.Position = Size;
			Console.WriteLine(file.ReadByte());
			Console.WriteLine(file.ReadByte());
			file.Position = Size + 10;
			Console.WriteLine(file.ReadByte());
			Console.WriteLine(file.ReadByte());

			file.Position = 0;
			uint hash = 2166136261u;
			int value;
			while ((value = file.ReadByte()) >= 0) hash = Hash(hash, value);
			Console.WriteLine(hash);
		}
	}

	// ---- file modes ----

	private static long LengthOf(string path)
	{
		using (var file = new FileStream(path, FileMode.Open, FileAccess.Read)) return file.Length;
	}

	private static void Modes()
	{
		Section("modes");
		Console.WriteLine(LengthOf(Name));

		Console.WriteLine(Thrown(() => new FileStream(Name, FileMode.CreateNew, FileAccess.Write).Dispose()));
		Console.WriteLine(LengthOf(Name));
		Console.WriteLine(Thrown(() => new FileStream(Other, FileMode.CreateNew, FileAccess.Write).Dispose()));
		Console.WriteLine(File.Exists(Other));
		File.Delete(Other);

		Console.WriteLine(Thrown(() => new FileStream(Other, FileMode.Open, FileAccess.Read).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream(Other, FileMode.Open).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream(Other, FileMode.Truncate, FileAccess.Write).Dispose()));
		Console.WriteLine(File.Exists(Other));

		// OpenOrCreate creates what is missing and keeps what is there
		Console.WriteLine(Thrown(() => new FileStream(Other, FileMode.OpenOrCreate, FileAccess.Read).Dispose()));
		Console.WriteLine(File.Exists(Other));
		Console.WriteLine(LengthOf(Other));
		using (var file = new FileStream(Name, FileMode.OpenOrCreate, FileAccess.Write))
		{
			Console.WriteLine(file.Position);
			file.WriteByte(9);
		}
		Console.WriteLine(LengthOf(Name));

		using (var file = new FileStream(Name, FileMode.Open))
		{
			Console.WriteLine(file.CanRead);
			Console.WriteLine(file.CanWrite);
			Console.WriteLine(file.ReadByte());
		}

		Console.WriteLine(Thrown(() => new FileStream(Name, FileMode.Truncate, FileAccess.Write).Dispose()));
		Console.WriteLine(LengthOf(Name));

		using (var file = new FileStream(Name, FileMode.Create, FileAccess.ReadWrite))
		{
			file.WriteByte(1);
			file.WriteByte(2);
		}
		Console.WriteLine(LengthOf(Name));
		Console.WriteLine(Thrown(() => new FileStream(Name, FileMode.Create).Dispose()));
		Console.WriteLine(LengthOf(Name));

		Console.WriteLine(Thrown(() => new FileStream("il2x-no-such-directory/file.bin", FileMode.Create, FileAccess.Write).Dispose()));

		// arguments
		Console.WriteLine(Thrown(() => new FileStream(null!, FileMode.Open).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream("", FileMode.Open).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream(Name, (FileMode)0).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream(Name, (FileMode)7).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream(Name, FileMode.Open, (FileAccess)0).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream(Name, FileMode.Open, FileAccess.Read, FileShare.Read, -1).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream(Name, FileMode.Create, FileAccess.Read).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream(Name, FileMode.CreateNew, FileAccess.Read).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream(Name, FileMode.Truncate, FileAccess.Read).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream(Name, FileMode.Append, FileAccess.Read).Dispose()));
		Console.WriteLine(Thrown(() => new FileStream(Name, FileMode.Append, FileAccess.ReadWrite).Dispose()));
		Console.WriteLine(LengthOf(Name));
	}

	private static void Append()
	{
		Section("append");
		File.Delete(Other);
		using (var file = new FileStream(Other, FileMode.Append))
		{
			Console.WriteLine(file.CanRead);
			Console.WriteLine(file.CanWrite);
			Console.WriteLine(file.Position);
			for (int i = 0; i != 5; ++i) file.WriteByte((byte)(i + 1));
		}

		using (var file = new FileStream(Other, FileMode.Append, FileAccess.Write))
		{
			Console.WriteLine(file.Position);
			Console.WriteLine(file.Length);
			file.WriteByte(6);
			file.WriteByte(7);

			// what was there before cannot be reached
			Console.WriteLine(Thrown(() => file.Seek(0, SeekOrigin.Begin)));
			Console.WriteLine(Thrown(() => file.Seek(4, SeekOrigin.Begin)));
			Console.WriteLine(Thrown(() => file.SetLength(4)));
			Console.WriteLine(file.Seek(5, SeekOrigin.Begin));
			file.WriteByte(8);
			Console.WriteLine(file.Position);
			Console.WriteLine(Thrown(() => file.ReadByte()));
		}

		byte[] bytes = File.ReadAllBytes(Other);
		string text = "";
		for (int i = 0; i != bytes.Length; ++i) text += bytes[i].ToString();
		Console.WriteLine(text);
	}

	private static void ChangeLength()
	{
		Section("length");
		using (var file = new FileStream(Name, FileMode.Create, FileAccess.ReadWrite))
		{
			for (int i = 0; i != 100; ++i) file.WriteByte((byte)(i + 1));

			file.SetLength(40);
			Console.WriteLine(file.Length);
			Console.WriteLine(file.Position);
			Console.WriteLine(file.ReadByte());

			file.Position = 10;
			file.SetLength(200);
			Console.WriteLine(file.Length);
			Console.WriteLine(file.Position);
			Console.WriteLine(file.ReadByte());

			file.Position = 39;
			Console.WriteLine(file.ReadByte());
			Console.WriteLine(file.ReadByte());
			file.Position = 199;
			Console.WriteLine(file.ReadByte());
			Console.WriteLine(file.ReadByte());

			Console.WriteLine(Thrown(() => file.SetLength(-1)));
		}
		Console.WriteLine(LengthOf(Name));

		using (var file = new FileStream(Name, FileMode.Open, FileAccess.Read))
		{
			Console.WriteLine(Thrown(() => file.SetLength(10)));
		}
		Console.WriteLine(LengthOf(Name));
	}

	// ---- the same work with different buffers ----

	private static void BufferSizes()
	{
		Section("buffer sizes");
		int[] sizes = { 0, 1, 2, 7, 64, 4096, 100000 };
		byte[] block = new byte[300];

		for (int i = 0; i != sizes.Length; ++i)
		{
			int written = 0;
			using (var file = new FileStream(Name, FileMode.Create, FileAccess.ReadWrite, FileShare.None, sizes[i]))
			{
				// single bytes and blocks of growing size, mixed
				for (int round = 0; round != 40; ++round)
				{
					file.WriteByte(Pattern(written++));

					int count = round * 7 % 290;
					for (int j = 0; j != count; ++j) block[j] = Pattern(written + j);
					file.Write(block, 0, count);
					written += count;
				}

				Console.WriteLine(file.Position == written && file.Length == written);

				// read it back the same way without reopening
				file.Position = 0;
				int position = 0;
				int wrong = 0;
				for (int round = 0; position < written; ++round)
				{
					if (file.ReadByte() != Pattern(position)) ++wrong;
					++position;

					int count = round * 11 % 290;
					int read = 0;
					while (read != count)
					{
						int result = file.Read(block, read, count - read);
						if (result == 0) break;
						read += result;
					}
					for (int j = 0; j != read; ++j)
					{
						if (block[j] != Pattern(position + j)) ++wrong;
					}
					position += read;
				}
				Console.WriteLine(sizes[i] + ": " + written + " " + position + " " + wrong);
			}
		}
	}

	// ---- misuse ----

	private static int Read(Stream stream, byte[] buffer, int offset, int count) => stream.Read(buffer, offset, count);

	private static void Errors()
	{
		Section("errors");
		byte[] buffer = new byte[16];

		using (var file = new FileStream(Name, FileMode.Open, FileAccess.Read))
		{
			Console.WriteLine(Thrown(() => file.WriteByte(1)));
			Console.WriteLine(Thrown(() => file.Write(buffer, 0, 4)));
			Console.WriteLine(Thrown(() => Read(file, null!, 0, 0)));
			Console.WriteLine(Thrown(() => Read(file, buffer, -1, 1)));
			Console.WriteLine(Thrown(() => Read(file, buffer, 0, -1)));
			Console.WriteLine(Thrown(() => Read(file, buffer, 0, 17)));
			Console.WriteLine(Thrown(() => Read(file, buffer, 17, 0)));
			Console.WriteLine(Thrown(() => Read(file, buffer, 16, 0)));
			Console.WriteLine(Thrown(() => file.Flush()));
		}

		var writeOnly = new FileStream(Other, FileMode.Create, FileAccess.Write);
		Console.WriteLine(Thrown(() => writeOnly.ReadByte()));
		Console.WriteLine(Thrown(() => Read(writeOnly, buffer, 0, 4)));
		Console.WriteLine(Thrown(() => writeOnly.Write(null!, 0, 0)));
		Console.WriteLine(Thrown(() => writeOnly.Write(buffer, 8, 9)));
		writeOnly.WriteByte(1);
		writeOnly.Dispose();

		// a closed stream
		Console.WriteLine(writeOnly.CanRead);
		Console.WriteLine(writeOnly.CanWrite);
		Console.WriteLine(writeOnly.CanSeek);
		Console.WriteLine(Thrown(() => writeOnly.WriteByte(1)));
		Console.WriteLine(Thrown(() => writeOnly.Write(buffer, 0, 4)));
		Console.WriteLine(Thrown(() => writeOnly.ReadByte()));
		Console.WriteLine(Thrown(() => writeOnly.Flush()));
		Console.WriteLine(Thrown(() => writeOnly.Seek(0, SeekOrigin.Begin)));
		Console.WriteLine(Thrown(() => { long position = writeOnly.Position; }));
		Console.WriteLine(Thrown(() => { long length = writeOnly.Length; }));
		Console.WriteLine(Thrown(() => writeOnly.SetLength(0)));
		Console.WriteLine(Thrown(() => writeOnly.Dispose()));
		Console.WriteLine(Thrown(() => writeOnly.Close()));
		Console.WriteLine(LengthOf(Other));
	}

	// ---- BinaryWriter ----

	private static void Dump(string path)
	{
		const string Digits = "0123456789ABCDEF";
		byte[] bytes = File.ReadAllBytes(path);
		Console.WriteLine(bytes.Length);

		char[] line = new char[48];
		int used = 0;
		for (int i = 0; i != bytes.Length; ++i)
		{
			line[used++] = Digits[bytes[i] >> 4];
			line[used++] = Digits[bytes[i] & 15];
			line[used++] = ' ';
			if (used == line.Length || i == bytes.Length - 1)
			{
				Console.WriteLine(new string(line, 0, used - 1));
				used = 0;
			}
		}
	}

	private static void Writer()
	{
		Section("binary writer");

		// the stream is closed by the writer and again by its own using statement
		using (var file = new FileStream(Name, FileMode.Create, FileAccess.Write))
		using (var writer = new BinaryWriter(file))
		{
			Console.WriteLine(writer.BaseStream == file);
			writer.Write(true);
			writer.Write(false);
			writer.Write((byte)0xAB);
			writer.Write((sbyte)-2);
			writer.Write((short)-1234);
			writer.Write((ushort)0xFEDC);
			writer.Write(0x12345678);
			writer.Write(-1);
			writer.Write(0x89ABCDEFu);
			writer.Write(0x0123456789ABCDEFL);
			writer.Write(long.MinValue);
			writer.Write(0xFEDCBA9876543210UL);
			writer.Write(1.5f);
			writer.Write(-2.25);
			writer.Write(double.PositiveInfinity);
			writer.Write(new byte[] { 1, 2, 3, 4 });
			writer.Write(new byte[] { 1, 2, 3, 4 }, 1, 2);
			Console.WriteLine(file.Position);
		}
		Dump(Name);

		using (var writer = new BinaryWriter(new FileStream(Name, FileMode.Create, FileAccess.Write)))
		{
			writer.Write('A');
			writer.Write('\u00E9');
			writer.Write('\u65E5');
			writer.Write(new[] { 'x', '\uD83D', '\uDE00', 'y', '\u00FC' });
			writer.Write(new[] { 'a', 'b', 'c', 'd' }, 1, 2);
			writer.Write("");
			writer.Write("h\u00E9llo \u65E5\u672C \uD83D\uDE00");

			// unpaired surrogates are replaced
			writer.Write("\uD83Dx\uDE00");

			// a length that needs two bytes
			writer.Write(new string('z', 130) + "\u00E9");
			writer.Write7BitEncodedInt(0);
			writer.Write7BitEncodedInt(127);
			writer.Write7BitEncodedInt(128);
			writer.Write7BitEncodedInt(300);
			writer.Write7BitEncodedInt(-1);

			Console.WriteLine(Thrown(() => writer.Write('\uD83D')));
			Console.WriteLine(Thrown(() => writer.Write((string)null!)));
			Console.WriteLine(Thrown(() => writer.Write((byte[])null!)));
			Console.WriteLine(Thrown(() => writer.Write(new char[2], 1, 2)));

			Console.WriteLine(writer.Seek(0, SeekOrigin.Current));
			writer.Seek(0, SeekOrigin.Begin);
			writer.Write('B');
			writer.Flush();

			Stream stream = writer.BaseStream;
			Console.WriteLine(stream.CanWrite);
			writer.Close();
			Console.WriteLine(stream.CanWrite);
		}
		Dump(Name);

		Console.WriteLine(Thrown(() => new BinaryWriter(null!)));
		using (var file = new FileStream(Name, FileMode.Open, FileAccess.Read))
		{
			Console.WriteLine(Thrown(() => new BinaryWriter(file)));
		}
	}

	// ---- File ----

	private static void Files()
	{
		Section("file");
		byte[] bytes = new byte[5000];
		for (int i = 0; i != bytes.Length; ++i) bytes[i] = Pattern(i * 3);

		File.WriteAllBytes(Other, bytes);
		byte[] copy = File.ReadAllBytes(Other);
		int wrong = 0;
		for (int i = 0; i != copy.Length && i != bytes.Length; ++i)
		{
			if (copy[i] != bytes[i]) ++wrong;
		}
		Console.WriteLine(copy.Length + " " + wrong);

		File.WriteAllBytes(Other, new byte[0]);
		Console.WriteLine(File.ReadAllBytes(Other).Length);

		using (FileStream file = File.Create(Other))
		{
			Console.WriteLine(file.CanRead && file.CanWrite);
			file.WriteByte(42);
		}
		using (FileStream file = File.OpenWrite(Other))
		{
			Console.WriteLine(file.CanRead);
			file.Seek(0, SeekOrigin.End);
			file.WriteByte(43);
		}
		using (FileStream file = File.OpenRead(Other))
		{
			Console.WriteLine(file.CanWrite);
			Console.WriteLine(file.ReadByte() + " " + file.ReadByte() + " " + file.ReadByte());
		}

		// copy one stream into another
		File.WriteAllBytes(Name, bytes);
		using (FileStream source = File.OpenRead(Name))
		using (FileStream destination = File.Create(Other))
		{
			source.CopyTo(destination);
			Console.WriteLine(destination.Length);
		}
		Console.WriteLine(LengthOf(Other));

		Console.WriteLine(File.Exists(Other));
		File.Delete(Other);
		Console.WriteLine(File.Exists(Other));
		Console.WriteLine(Thrown(() => File.Delete(Other)));
		Console.WriteLine(Thrown(() => File.ReadAllBytes(Other)));
		Console.WriteLine(Thrown(() => File.Delete(null!)));
		Console.WriteLine(Thrown(() => File.WriteAllBytes(Other, null!)));
		Console.WriteLine(File.Exists(null));
		Console.WriteLine(File.Exists(""));
		Console.WriteLine(File.Exists("il2x-no-such-directory/file.bin"));
	}

	private static void UnicodeName()
	{
		Section("unicode name");
		const string Unicode = "il2x-fileio-\u00FC\u0442\u0435\u0441\u0442-\u65E5\u672C-\uD83D\uDE00.bin";

		File.Delete(Unicode);
		Console.WriteLine(File.Exists(Unicode));
		using (var file = new FileStream(Unicode, FileMode.CreateNew, FileAccess.Write))
		{
			file.WriteByte(1);
			file.WriteByte(2);
			file.WriteByte(3);
		}
		Console.WriteLine(File.Exists(Unicode));
		Console.WriteLine(LengthOf(Unicode));
		File.Delete(Unicode);
		Console.WriteLine(File.Exists(Unicode));
	}
}
