using System;
using System.IO;
using System.Text;

// StreamWriter and StreamReader with the encodings there are: the bytes that are written, byte order marks,
// and how a reader finds the encoding of what it reads.
internal static class Program
{
	private const string FileName = "il2x_text_encoding_test.txt";

	// "hé €" and a character outside of the first 65536, which takes two UTF-16 units
	private const string Sample = "h\u00E9 \u20AC \uD83D\uDE00!";

	private static int Main()
	{
		try
		{
			File.Delete(FileName);
			Writers();
			WriterDetails();
			Readers();
			ReaderDetails();
			Files();
			File.Delete(FileName);
			Console.WriteLine(File.Exists(FileName) ? "file left behind" : "done");
		}
		catch (Exception e)
		{
			Console.WriteLine("FAILED: " + e);
			return 1;
		}
		return 0;
	}

	private static string Hex(byte[] bytes)
	{
		var text = new StringBuilder();
		for (int i = 0; i < bytes.Length; i++)
		{
			if (i != 0) text.Append(' ');
			text.Append(bytes[i].ToString("X2"));
		}
		return text.ToString();
	}

	/// <summary>A text with every character outside of ASCII as its number.</summary>
	private static string Show(string? text)
	{
		if (text == null) return "(null)";
		var result = new StringBuilder("'");
		foreach (char c in text)
		{
			if (c == '\r') result.Append("\\r");
			else if (c == '\n') result.Append("\\n");
			else if (c > '~' || c < ' ') result.Append("\\u").Append(((int)c).ToString("X4"));
			else result.Append(c);
		}
		return result.Append('\'').ToString();
	}

	private static byte[] Written(Encoding? encoding, string text)
	{
		var stream = new MemoryStream();
		using (StreamWriter writer = encoding == null ? new StreamWriter(stream) : new StreamWriter(stream, encoding))
		{
			writer.Write(text);
		}
		return stream.ToArray();
	}

	private static void Writers()
	{
		Console.WriteLine("-- writers");
		Console.WriteLine("none: " + Hex(Written(null, Sample)));
		Console.WriteLine("UTF8: " + Hex(Written(Encoding.UTF8, Sample)));
		Console.WriteLine("UTF8 without mark: " + Hex(Written(new UTF8Encoding(false), Sample)));
		Console.WriteLine("UTF8 with mark: " + Hex(Written(new UTF8Encoding(true), Sample)));
		Console.WriteLine("Unicode: " + Hex(Written(Encoding.Unicode, Sample)));
		Console.WriteLine("BigEndianUnicode: " + Hex(Written(Encoding.BigEndianUnicode, Sample)));
		Console.WriteLine("Unicode without mark: " + Hex(Written(new UnicodeEncoding(false, false), Sample)));
		Console.WriteLine("UTF32: " + Hex(Written(Encoding.UTF32, Sample)));
		Console.WriteLine("UTF32 big endian: " + Hex(Written(new UTF32Encoding(true, true), Sample)));
		Console.WriteLine("UTF32 without mark: " + Hex(Written(new UTF32Encoding(false, false), Sample)));
		Console.WriteLine("Latin1: " + Hex(Written(Encoding.Latin1, Sample)));
		Console.WriteLine("ASCII: " + Hex(Written(Encoding.ASCII, Sample)));
		Console.WriteLine("named utf-16: " + Hex(Written(Encoding.GetEncoding("utf-16"), "a")));
		Console.WriteLine("named utf-8: " + Hex(Written(Encoding.GetEncoding("utf-8"), "a")));
		Console.WriteLine("named iso-8859-1: " + Hex(Written(Encoding.GetEncoding("iso-8859-1"), "\u00FF")));

		Console.WriteLine("nothing written, UTF8: " + Hex(Written(Encoding.UTF8, "")));
		Console.WriteLine("nothing written, Unicode: " + Hex(Written(Encoding.Unicode, "")));
		Console.WriteLine("nothing written, none: " + Hex(Written(null, "")) + ".");

		var encodings = new Encoding[] { new StreamWriter(new MemoryStream()).Encoding, new StreamWriter(new MemoryStream(), Encoding.Unicode).Encoding, new StreamWriter(new MemoryStream(), Encoding.Latin1).Encoding };
		foreach (Encoding encoding in encodings) Console.WriteLine("encoding: " + encoding.WebName + " " + encoding.CodePage + " mark " + encoding.GetPreamble().Length);
	}

	private static void WriterDetails()
	{
		Console.WriteLine("-- writer details");

		// the mark is written with the first bytes, and only at the start of a stream
		var stream = new MemoryStream();
		var writer = new StreamWriter(stream, Encoding.UTF8);
		Console.WriteLine("created: " + stream.Length);
		writer.Write('a');
		Console.WriteLine("written: " + stream.Length);
		writer.Flush();
		Console.WriteLine("flushed: " + Hex(stream.ToArray()));
		writer.Write('b');
		writer.Flush();
		Console.WriteLine("again: " + Hex(stream.ToArray()));

		stream = new MemoryStream();
		writer = new StreamWriter(stream, Encoding.Unicode);
		writer.Flush();
		Console.WriteLine("flush without text: " + Hex(stream.ToArray()));
		writer.AutoFlush = true;
		writer.Write("ab");
		Console.WriteLine("auto flush: " + Hex(stream.ToArray()));

		stream = new MemoryStream();
		writer = new StreamWriter(stream, Encoding.UTF8);
		writer.AutoFlush = true;
		Console.WriteLine("auto flush alone: " + Hex(stream.ToArray()));

		stream = new MemoryStream();
		stream.WriteByte(0x2A);
		writer = new StreamWriter(stream, Encoding.UTF8);
		writer.Write("a");
		writer.Flush();
		Console.WriteLine("not at the start: " + Hex(stream.ToArray()));

		stream = new MemoryStream(new byte[8]);
		stream.Position = 0;
		writer = new StreamWriter(stream, Encoding.Unicode);
		writer.Write("a");
		writer.Flush();
		Console.WriteLine("at the start of what is there: " + Hex(stream.ToArray()));

		// more than the buffer holds, with pairs that the end of the buffer splits
		foreach (Encoding encoding in new Encoding[] { new UTF8Encoding(false), new UnicodeEncoding(false, false), new UnicodeEncoding(true, false), new UTF32Encoding(false, false), Encoding.Latin1 })
		{
			stream = new MemoryStream();
			using (writer = new StreamWriter(stream, encoding, 128))
			{
				for (int i = 0; i < 200; i++)
				{
					writer.Write(i % 3 == 0 ? "x" : "\uD83D\uDE00");
					if (i == 100) writer.Flush();
				}
			}
			byte[] bytes = stream.ToArray();
			string back = encoding.GetString(bytes);
			int sum = 0;
			foreach (byte b in bytes) sum = (sum * 31 + b) & 0xFFFFFF;
			Console.WriteLine(encoding.WebName + ": " + bytes.Length + " bytes, sum " + sum + ", " + back.Length + " characters, replaced " + Count(back, '\uFFFD') + ", question marks " + Count(back, '?'));
		}

		// half a pair at the very end
		Console.WriteLine("half a pair, utf-16: " + Hex(Written(new UnicodeEncoding(false, false), "a\uD83D")));
		Console.WriteLine("half a pair, utf-8: " + Hex(Written(new UTF8Encoding(false), "a\uD83D")));
		Console.WriteLine("second half alone, utf-8: " + Hex(Written(new UTF8Encoding(false), "\uDE00a")));

		// lines
		stream = new MemoryStream();
		using (writer = new StreamWriter(stream, new UnicodeEncoding(true, true)))
		{
			writer.NewLine = "\n";
			writer.WriteLine("a");
			writer.WriteLine(12);
			writer.Write(1.5);
		}
		Console.WriteLine("lines: " + Hex(stream.ToArray()));
	}

	private static int Count(string text, char what)
	{
		int count = 0;
		foreach (char c in text)
		{
			if (c == what) count++;
		}
		return count;
	}

	private static byte[] Join(byte[] first, byte[] second)
	{
		byte[] all = new byte[first.Length + second.Length];
		Array.Copy(first, 0, all, 0, first.Length);
		Array.Copy(second, 0, all, first.Length, second.Length);
		return all;
	}

	private static void Read(string what, byte[] bytes, Encoding? encoding, bool detect)
	{
		StreamReader reader = encoding == null ? new StreamReader(new MemoryStream(bytes), detect) : new StreamReader(new MemoryStream(bytes), encoding, detect);
		string before = reader.CurrentEncoding.WebName;
		string text = reader.ReadToEnd();
		Console.WriteLine(what + ": " + Show(text) + " " + before + " -> " + reader.CurrentEncoding.WebName);
	}

	private static void Readers()
	{
		Console.WriteLine("-- readers");
		byte[] utf8 = Encoding.UTF8.GetBytes(Sample);
		byte[] utf16 = Encoding.Unicode.GetBytes(Sample);
		byte[] utf16BigEndian = Encoding.BigEndianUnicode.GetBytes(Sample);
		byte[] utf32 = Encoding.UTF32.GetBytes(Sample);
		byte[] utf32BigEndian = new UTF32Encoding(true, false).GetBytes(Sample);
		byte[] latin1 = Encoding.Latin1.GetBytes("h\u00E9\u00FF");

		// with a mark
		Read("utf-8 mark", Join(Encoding.UTF8.GetPreamble(), utf8), null, true);
		Read("utf-16 mark", Join(Encoding.Unicode.GetPreamble(), utf16), null, true);
		Read("utf-16 big endian mark", Join(Encoding.BigEndianUnicode.GetPreamble(), utf16BigEndian), null, true);
		Read("utf-32 mark", Join(Encoding.UTF32.GetPreamble(), utf32), null, true);
		Read("utf-32 big endian mark", Join(new UTF32Encoding(true, true).GetPreamble(), utf32BigEndian), null, true);

		// a mark wins over the encoding that is given
		Read("utf-16 mark, told Latin1", Join(Encoding.Unicode.GetPreamble(), utf16), Encoding.Latin1, true);
		Read("utf-8 mark, told Unicode", Join(Encoding.UTF8.GetPreamble(), utf8), Encoding.Unicode, true);
		Read("utf-32 mark, told ASCII", Join(Encoding.UTF32.GetPreamble(), utf32), Encoding.ASCII, true);

		// unless the reader is told not to look
		Read("utf-16 mark, told Latin1, not looking", Join(Encoding.Unicode.GetPreamble(), Encoding.Unicode.GetBytes("ab")), Encoding.Latin1, false);
		Read("utf-8 mark, told UTF8, not looking", Join(Encoding.UTF8.GetPreamble(), utf8), Encoding.UTF8, false);
		Read("utf-8 mark, told UTF8 without mark, not looking", Join(Encoding.UTF8.GetPreamble(), utf8), new UTF8Encoding(false), false);
		Read("utf-8 mark, not looking", Join(Encoding.UTF8.GetPreamble(), utf8), null, false);
		Read("utf-16 mark, told Unicode, not looking", Join(Encoding.Unicode.GetPreamble(), utf16), Encoding.Unicode, false);
		Read("utf-16 mark, told Unicode without mark, not looking", Join(Encoding.Unicode.GetPreamble(), utf16), new UnicodeEncoding(false, false), false);
		Read("utf-16 big endian mark, told Unicode, not looking", Join(Encoding.BigEndianUnicode.GetPreamble(), Encoding.BigEndianUnicode.GetBytes("a")), Encoding.Unicode, false);

		// without a mark
		Read("utf-8", utf8, null, true);
		Read("utf-16, told Unicode", utf16, Encoding.Unicode, true);
		Read("utf-16 big endian, told so", utf16BigEndian, Encoding.BigEndianUnicode, true);
		Read("utf-32, told UTF32", utf32, Encoding.UTF32, true);
		Read("utf-32 big endian, told so", utf32BigEndian, new UTF32Encoding(true, true), true);
		Read("latin1, told Latin1", latin1, Encoding.Latin1, true);
		Read("latin1, told ASCII", latin1, Encoding.ASCII, true);
		Read("latin1, told nothing", latin1, null, true);
		Read("utf-16, told nothing", Encoding.Unicode.GetBytes("ab"), null, true);

		// short and odd
		Read("empty", new byte[0], null, true);
		Read("one byte", new byte[] { 0x41 }, null, true);
		Read("EF", new byte[] { 0xEF }, null, true);
		Read("EF BB", new byte[] { 0xEF, 0xBB }, null, true);
		Read("EF BB BF", new byte[] { 0xEF, 0xBB, 0xBF }, null, true);
		Read("FF", new byte[] { 0xFF }, null, true);
		Read("FF FE", new byte[] { 0xFF, 0xFE }, null, true);
		Read("FE FF", new byte[] { 0xFE, 0xFF }, null, true);
		Read("FF FE 41", new byte[] { 0xFF, 0xFE, 0x41 }, null, true);
		Read("FF FE 41 00", new byte[] { 0xFF, 0xFE, 0x41, 0x00 }, null, true);
		Read("FF FE 00 00", new byte[] { 0xFF, 0xFE, 0x00, 0x00 }, null, true);
		Read("FF FE 00 00 41 00 00 00", new byte[] { 0xFF, 0xFE, 0x00, 0x00, 0x41, 0x00, 0x00, 0x00 }, null, true);
		Read("FF FE 00 00 41 00", new byte[] { 0xFF, 0xFE, 0x00, 0x00, 0x41, 0x00 }, null, true);
		Read("00 00 FE FF 00 00 00 41", new byte[] { 0x00, 0x00, 0xFE, 0xFF, 0x00, 0x00, 0x00, 0x41 }, null, true);
		Read("00 00 FE", new byte[] { 0x00, 0x00, 0xFE }, null, true);
		Read("utf-16, odd length", new byte[] { 0x41, 0x00, 0x42 }, Encoding.Unicode, true);
		Read("utf-16, half a pair", new byte[] { 0x41, 0x00, 0x3D, 0xD8 }, Encoding.Unicode, true);
		Read("utf-32, three bytes too many", new byte[] { 0x41, 0x00, 0x00, 0x00, 0x42, 0x00, 0x00 }, Encoding.UTF32, true);
		Read("utf-32, too high", new byte[] { 0x00, 0x00, 0x11, 0x00, 0x41, 0x00, 0x00, 0x00 }, Encoding.UTF32, true);
	}

	/// <summary>A stream that hands out its bytes a few at a time, like a network does.</summary>
	private sealed class Trickle : Stream
	{
		private readonly byte[] _bytes;
		private readonly int _step;
		private int _position;

		public Trickle(byte[] bytes, int step)
		{
			_bytes = bytes;
			_step = step;
		}

		public override bool CanRead => true;
		public override bool CanSeek => false;
		public override bool CanWrite => false;
		public override long Length => throw new NotSupportedException();
		public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
		public override void Flush() { }

		public override int Read(byte[] buffer, int offset, int count)
		{
			int n = _bytes.Length - _position;
			if (n > _step) n = _step;
			if (n > count) n = count;
			Array.Copy(_bytes, _position, buffer, offset, n);
			_position += n;
			return n;
		}

		public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
		public override void SetLength(long value) => throw new NotSupportedException();
		public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
	}

	private static void ReaderDetails()
	{
		Console.WriteLine("-- reader details");

		// long texts in every encoding, through buffers that split characters
		var text = new StringBuilder();
		for (int i = 0; i < 700; i++) text.Append(i % 7 == 0 ? "\uD83D\uDE00" : i % 5 == 0 ? "\u20AC" : i % 3 == 0 ? "\u00E9" : "a");
		string all = text.ToString();

		foreach (Encoding encoding in new Encoding[] { Encoding.UTF8, Encoding.Unicode, Encoding.BigEndianUnicode, Encoding.UTF32, new UTF32Encoding(true, true) })
		{
			byte[] bytes = Join(encoding.GetPreamble(), encoding.GetBytes(all));
			foreach (int step in new[] { 3, 5, 7, 1000 })
			{
				var reader = new StreamReader(new Trickle(bytes, step), Encoding.Latin1, true, 128);
				string read = reader.ReadToEnd();
				Console.WriteLine(encoding.WebName + " in steps of " + step + ": " + (read == all ? "same" : "DIFFERENT, " + read.Length + " characters, starts " + Show(read.Substring(0, Math.Min(12, read.Length)))) + " " + reader.CurrentEncoding.WebName);
			}
		}

		// character by character, and lines
		byte[] lines = Join(Encoding.Unicode.GetPreamble(), Encoding.Unicode.GetBytes("one\r\ntw\u00F6\nthree\rfour"));
		var lineReader = new StreamReader(new Trickle(lines, 3));
		Console.WriteLine("peek: " + (char)lineReader.Peek() + " " + lineReader.CurrentEncoding.WebName);
		Console.WriteLine("read: " + (char)lineReader.Read() + (char)lineReader.Read());
		string? line;
		while ((line = lineReader.ReadLine()) != null) Console.WriteLine("line: " + Show(line));
		Console.WriteLine("end: " + lineReader.EndOfStream + " " + lineReader.Read() + " " + lineReader.Peek());

		// the encoding is known once something was read
		var late = new StreamReader(new MemoryStream(Join(Encoding.BigEndianUnicode.GetPreamble(), Encoding.BigEndianUnicode.GetBytes("xyz"))));
		Console.WriteLine("before: " + late.CurrentEncoding.WebName);
		char[] buffer = new char[2];
		int count = late.Read(buffer, 0, 2);
		Console.WriteLine("after: " + late.CurrentEncoding.WebName + " " + count + " " + new string(buffer, 0, count) + " " + Show(late.ReadToEnd()));

		// a mark in the middle is a character like every other
		Read("mark in the middle", Join(Encoding.UTF8.GetBytes("a"), Join(Encoding.UTF8.GetPreamble(), Encoding.UTF8.GetBytes("b"))), null, true);
		Read("two marks", Join(Encoding.UTF8.GetPreamble(), Join(Encoding.UTF8.GetPreamble(), Encoding.UTF8.GetBytes("b"))), null, true);

		// written by a writer, read by a reader
		foreach (Encoding encoding in new Encoding[] { Encoding.UTF8, Encoding.Unicode, Encoding.BigEndianUnicode, Encoding.UTF32 })
		{
			var stream = new MemoryStream();
			var writer = new StreamWriter(stream, encoding);
			writer.Write(Sample);
			writer.Flush();
			stream.Position = 0;
			var reader = new StreamReader(stream);
			Console.WriteLine("round trip " + encoding.WebName + ": " + (reader.ReadToEnd() == Sample) + " " + reader.CurrentEncoding.WebName + " " + stream.Length);
		}
	}

	private static void Files()
	{
		Console.WriteLine("-- files");
		File.WriteAllText(FileName, Sample);
		Console.WriteLine("WriteAllText: " + Hex(File.ReadAllBytes(FileName)));
		File.WriteAllText(FileName, Sample, Encoding.UTF8);
		Console.WriteLine("WriteAllText UTF8: " + Hex(File.ReadAllBytes(FileName)) + " " + Show(File.ReadAllText(FileName)));
		File.WriteAllText(FileName, "ab", Encoding.Unicode);
		Console.WriteLine("WriteAllText Unicode: " + Hex(File.ReadAllBytes(FileName)) + " " + Show(File.ReadAllText(FileName)) + " " + Show(File.ReadAllText(FileName, Encoding.Latin1)));
		File.WriteAllText(FileName, "ab", Encoding.BigEndianUnicode);
		Console.WriteLine("WriteAllText BigEndianUnicode: " + Hex(File.ReadAllBytes(FileName)) + " " + Show(File.ReadAllText(FileName)));
		File.WriteAllText(FileName, "ab", Encoding.UTF32);
		Console.WriteLine("WriteAllText UTF32: " + Hex(File.ReadAllBytes(FileName)) + " " + Show(File.ReadAllText(FileName)));
		File.WriteAllText(FileName, "h\u00E9", Encoding.Latin1);
		Console.WriteLine("WriteAllText Latin1: " + Hex(File.ReadAllBytes(FileName)) + " " + Show(File.ReadAllText(FileName)) + " " + Show(File.ReadAllText(FileName, Encoding.Latin1)));

		File.WriteAllText(FileName, "", Encoding.UTF8);
		Console.WriteLine("empty UTF8: " + Hex(File.ReadAllBytes(FileName)) + ".");
		File.WriteAllText(FileName, "");
		Console.WriteLine("empty: " + Hex(File.ReadAllBytes(FileName)) + ".");

		// what is added to a file gets no mark, unless the file is empty
		File.AppendAllText(FileName, "a", Encoding.UTF8);
		File.AppendAllText(FileName, "b", Encoding.UTF8);
		Console.WriteLine("AppendAllText UTF8: " + Hex(File.ReadAllBytes(FileName)));
		File.Delete(FileName);
		File.AppendAllText(FileName, "a", Encoding.Unicode);
		File.AppendAllText(FileName, "b", Encoding.Unicode);
		Console.WriteLine("AppendAllText Unicode: " + Hex(File.ReadAllBytes(FileName)));
		File.Delete(FileName);
		File.AppendAllText(FileName, "a");
		File.AppendAllText(FileName, "b");
		Console.WriteLine("AppendAllText: " + Hex(File.ReadAllBytes(FileName)));

		File.WriteAllLines(FileName, new[] { "one", "tw\u00F6" });
		Console.WriteLine("WriteAllLines: " + Hex(File.ReadAllBytes(FileName)).Replace("0D 0A", "0A"));
		File.WriteAllLines(FileName, new[] { "one", "tw\u00F6" }, Encoding.Unicode);
		Console.WriteLine("WriteAllLines Unicode: " + Hex(File.ReadAllBytes(FileName)).Replace("0D 00 0A", "0A") + " " + string.Join("|", File.ReadAllLines(FileName)).Length);

		using (var writer = new StreamWriter(FileName))
		{
			writer.Write("x\u00E9");
		}
		Console.WriteLine("writer on a file: " + Hex(File.ReadAllBytes(FileName)));
		using (var writer = new StreamWriter(FileName, false, Encoding.UTF8))
		{
			writer.Write("x\u00E9");
		}
		Console.WriteLine("writer on a file, UTF8: " + Hex(File.ReadAllBytes(FileName)));
		using (var writer = new StreamWriter(FileName, true, Encoding.UTF8))
		{
			writer.Write("y");
		}
		Console.WriteLine("appending writer, UTF8: " + Hex(File.ReadAllBytes(FileName)));
		using (var reader = new StreamReader(FileName))
		{
			Console.WriteLine("reader on a file: " + Show(reader.ReadToEnd()) + " " + reader.CurrentEncoding.WebName);
		}
		using (StreamWriter writer = File.CreateText(FileName))
		{
			writer.Write("\u00E9");
		}
		using (StreamWriter writer = File.AppendText(FileName))
		{
			writer.Write("\u00E9");
		}
		using (StreamReader reader = File.OpenText(FileName))
		{
			Console.WriteLine("CreateText, AppendText, OpenText: " + Hex(File.ReadAllBytes(FileName)) + " " + Show(reader.ReadToEnd()));
		}
	}
}
