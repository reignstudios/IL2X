using System;
using System.Globalization;
using System.Text;

internal static partial class Program
{
	private static void Conversions()
	{
		Section("Convert");

		P("ToInt32 rounding", Convert.ToInt32(3.5).ToString() + " " + Convert.ToInt32(2.5).ToString() + " " + Convert.ToInt32(-2.5).ToString() + " " + Convert.ToInt32(-3.5).ToString() + " " + Convert.ToInt32(2.4f).ToString() + " " + Convert.ToInt32(2.6f).ToString() + " " + Convert.ToInt64(1e15 + 0.5).ToString() + " " + Convert.ToInt16(-0.5).ToString() + " " + Convert.ToByte(255.4).ToString() + " " + Try(() => Convert.ToByte(255.5).ToString()) + " " + Try(() => Convert.ToInt32(1e10).ToString()) + " " + Try(() => Convert.ToInt32(double.NaN).ToString()) + " " + Try(() => Convert.ToUInt32(-1.0).ToString()) + " " + Convert.ToUInt32(-0.4).ToString() + " " + Convert.ToUInt64(1.5).ToString() + " " + Convert.ToSByte(-128.4).ToString());
		P("ToInt32", Convert.ToInt32("42").ToString() + " " + Convert.ToInt32("  -12  ").ToString() + " " + Convert.ToInt32((string?)null).ToString() + " " + Convert.ToInt32(true).ToString() + " " + Convert.ToInt32(false).ToString() + " " + Convert.ToInt32('A').ToString() + " " + Convert.ToInt32(77L).ToString() + " " + Convert.ToInt32((byte)7).ToString() + " " + Convert.ToInt32(7u).ToString() + " " + Try(() => Convert.ToInt32("x").ToString()) + " " + Try(() => Convert.ToInt32("99999999999").ToString()) + " " + Try(() => Convert.ToInt32(long.MaxValue).ToString()) + " " + Try(() => Convert.ToInt32(uint.MaxValue).ToString()) + " " + Convert.ToInt32("12", CultureInfo.InvariantCulture).ToString());
		P("integers", Convert.ToByte("255").ToString() + " " + Try(() => Convert.ToByte(256).ToString()) + " " + Try(() => Convert.ToByte(-1).ToString()) + " " + Convert.ToSByte("-128").ToString() + " " + Try(() => Convert.ToSByte(128).ToString()) + " " + Convert.ToInt16("-5").ToString() + " " + Try(() => Convert.ToInt16(40000).ToString()) + " " + Convert.ToUInt16('A').ToString() + " " + Try(() => Convert.ToUInt16(-1).ToString()) + " " + Convert.ToUInt32("4000000000").ToString() + " " + Try(() => Convert.ToUInt32(-1L).ToString()) + " " + Convert.ToInt64("-9000000000").ToString() + " " + Try(() => Convert.ToInt64(ulong.MaxValue).ToString()) + " " + Convert.ToUInt64("18000000000000000000").ToString() + " " + Try(() => Convert.ToUInt64(-1).ToString()) + " " + Convert.ToInt64(true).ToString() + " " + Convert.ToByte('c').ToString() + " " + Try(() => Convert.ToByte('\u0100').ToString()));
		P("ToBoolean", Convert.ToBoolean("true").ToString() + " " + Convert.ToBoolean(" FALSE ").ToString() + " " + Convert.ToBoolean(0).ToString() + " " + Convert.ToBoolean(2).ToString() + " " + Convert.ToBoolean(0.0).ToString() + " " + Convert.ToBoolean(0.1f).ToString() + " " + Convert.ToBoolean((string?)null).ToString() + " " + Convert.ToBoolean(5L).ToString() + " " + Convert.ToBoolean((byte)0).ToString() + " " + Try(() => Convert.ToBoolean("yes").ToString()) + " " + Try(() => Convert.ToBoolean('c').ToString()));
		P("ToChar", Convert.ToChar(65).ToString() + " " + Convert.ToChar("x").ToString() + " " + Convert.ToChar((byte)66).ToString() + " " + Convert.ToChar(67L).ToString() + " " + Convert.ToChar((ushort)68).ToString() + " " + Try(() => Convert.ToChar("xy").ToString()) + " " + Try(() => Convert.ToChar(-1).ToString()) + " " + Try(() => Convert.ToChar(70000).ToString()) + " " + Try(() => Convert.ToChar(1.5).ToString()) + " " + Try(() => Convert.ToChar(true).ToString()) + " " + Try(() => Convert.ToChar((string)null!).ToString()));
		P("floating point", Convert.ToDouble("1.5").ToString() + " " + Convert.ToDouble(5).ToString() + " " + Convert.ToDouble(true).ToString() + " " + Convert.ToDouble((string?)null).ToString() + " " + Convert.ToDouble(1.5f).ToString() + " " + Convert.ToDouble(0.1f).ToString() + " " + Convert.ToDouble(ulong.MaxValue).ToString() + " " + Convert.ToSingle("0.1").ToString() + " " + Convert.ToSingle(1e300).ToString() + " " + Convert.ToSingle(16777217).ToString() + " " + Convert.ToSingle(false).ToString() + " " + Convert.ToDouble("1e3", CultureInfo.InvariantCulture).ToString() + " " + Try(() => Convert.ToDouble("x").ToString()) + " " + Try(() => Convert.ToDouble('c').ToString()) + " " + Try(() => Convert.ToSingle('c').ToString()));
		P("ToString", Convert.ToString(42) + " " + Convert.ToString(-42L) + " " + Convert.ToString(1.5) + " " + Convert.ToString(0.1f) + " " + Convert.ToString(true) + " " + Convert.ToString('c') + " " + Convert.ToString((byte)7) + " " + Convert.ToString((sbyte)-7) + " " + Convert.ToString((short)-7) + " " + Convert.ToString((ushort)7) + " " + Convert.ToString(7u) + " " + Convert.ToString(7UL) + " " + Convert.ToString("s") + " " + Convert.ToString((string?)null) + " [" + Convert.ToString((object?)null) + "] " + Convert.ToString(1.5, CultureInfo.InvariantCulture) + " " + Convert.ToString(42, CultureInfo.InvariantCulture) + " " + Convert.ToString((object)new Named("n")) + " " + Convert.ToString((object)2.5f));
		P("ToString base", Convert.ToString(255, 16) + " " + Convert.ToString(255, 2) + " " + Convert.ToString(8, 8) + " " + Convert.ToString(-1, 2) + " " + Convert.ToString(-1, 16) + " " + Convert.ToString(-10, 10) + " " + Convert.ToString(0, 2) + " " + Convert.ToString((byte)255, 2) + " " + Convert.ToString((short)-1, 16) + " " + Convert.ToString((short)-1, 8) + " " + Convert.ToString(long.MinValue, 16) + " " + Convert.ToString(-1L, 8) + " " + Convert.ToString(123456789012L, 10) + " " + Convert.ToString(int.MinValue, 2) + " " + Try(() => Convert.ToString(5, 3)));
		P("from base", Convert.ToInt32("ff", 16).ToString() + " " + Convert.ToInt32("FF", 16).ToString() + " " + Convert.ToInt32("0xFF", 16).ToString() + " " + Convert.ToInt32("0Xff", 16).ToString() + " " + Convert.ToInt32("11111111111111111111111111111111", 2).ToString() + " " + Convert.ToInt32("-12", 10).ToString() + " " + Convert.ToInt32("777", 8).ToString() + " " + Convert.ToInt32("80000000", 16).ToString() + " " + Convert.ToInt32((string?)null, 16).ToString() + " " + Convert.ToInt32("101", 2).ToString() + " " + Try(() => Convert.ToInt32("8", 8).ToString()) + " " + Try(() => Convert.ToInt32("100000000", 16).ToString()) + " " + Try(() => Convert.ToInt32("12", 5).ToString()) + " " + Try(() => Convert.ToInt32("zz", 16).ToString()) + " " + Try(() => Convert.ToInt32("-ff", 16).ToString()) + " " + Try(() => Convert.ToInt32("2147483648", 10).ToString()) + " " + Try(() => Convert.ToInt32("1 ", 10).ToString()));
		P("from base types", Convert.ToByte("ff", 16).ToString() + " " + Try(() => Convert.ToByte("100", 16).ToString()) + " " + Convert.ToSByte("ff", 16).ToString() + " " + Convert.ToSByte("80", 16).ToString() + " " + Try(() => Convert.ToSByte("100", 16).ToString()) + " " + Convert.ToInt16("ffff", 16).ToString() + " " + Convert.ToInt16("8000", 16).ToString() + " " + Convert.ToInt16("-5", 10).ToString() + " " + Convert.ToUInt16("ffff", 16).ToString() + " " + Convert.ToUInt32("ffffffff", 16).ToString() + " " + Convert.ToUInt32("4294967295", 10).ToString() + " " + Convert.ToInt64("ffffffffffffffff", 16).ToString() + " " + Convert.ToInt64("7fffffffffffffff", 16).ToString() + " " + Convert.ToInt64("-9223372036854775808", 10).ToString() + " " + Convert.ToUInt64("ffffffffffffffff", 16).ToString() + " " + Convert.ToUInt64("1777777777777777777777", 8).ToString() + " " + Try(() => Convert.ToUInt64("10000000000000000", 16).ToString()) + " " + Convert.ToInt64("1010", 2).ToString());
		P("objects", Convert.ToInt32((object)"12").ToString() + " " + Convert.ToInt32((object)3.7).ToString() + " " + Convert.ToDouble((object)3).ToString() + " " + Convert.ToBoolean((object?)null).ToString() + " " + Convert.ToInt32((object?)null).ToString() + " " + Convert.ToString((object)1.5) + " " + Convert.ToInt64((object)(byte)5).ToString() + " " + Convert.ToChar((object)65).ToString() + " " + Convert.ToString((object)'c') + " " + Convert.ToSingle((object)"2.5").ToString() + " " + Convert.ToByte((object)true).ToString() + " " + Convert.ToUInt16((object)'A').ToString() + " " + Convert.ToDouble((object)2.5f).ToString() + " " + Convert.ToBoolean((object)"True").ToString() + " " + Convert.ToInt16((object)(sbyte)-3).ToString() + " " + Convert.ToUInt64((object)7L).ToString() + " " + Convert.ToSByte((object)(short)-3).ToString() + " " + Try(() => Convert.ToUInt32((object)-1).ToString()) + " " + Try(() => Convert.ToInt32((object)new Named("x")).ToString()) + " " + Try(() => Convert.ToInt32((object)"x").ToString()));

		// Base64
		StringBuilder line = new StringBuilder();
		for (int length = 0; length <= 7; ++length)
		{
			byte[] data = new byte[length];
			for (int i = 0; i < length; ++i) data[i] = (byte)(i * 37 + 250);
			string encoded = Convert.ToBase64String(data);
			byte[] decoded = Convert.FromBase64String(encoded);
			line.Append('[').Append(encoded).Append("] ").Append(Hex(decoded)).Append("; ");
		}
		P("Base64", line.ToString());

		byte[] many = new byte[100];
		for (int i = 0; i < many.Length; ++i) many[i] = (byte)(i * 7);
		string broken = Convert.ToBase64String(many, Base64FormattingOptions.InsertLineBreaks);
		P("Base64 lines", broken.Replace("\r\n", "|") + " " + broken.Length.ToString() + " " + Convert.ToBase64String(many, 10, 5) + " " + Convert.ToBase64String(many, 0, 58, Base64FormattingOptions.InsertLineBreaks).Length.ToString() + " " + Convert.ToBase64String(many.AsSpan(1, 4)) + " " + Convert.FromBase64String(broken).Length.ToString());
		char[] characters = new char[12];
		int written = Convert.ToBase64CharArray(many, 1, 7, characters, 0);
		P("Base64 chars", written.ToString() + " " + new string(characters, 0, written) + " " + Hex(Convert.FromBase64CharArray(characters, 0, written)) + " " + Try(() => Convert.ToBase64CharArray(many, 0, 30, characters, 0).ToString()));
		bool ok = Convert.TryToBase64Chars(many.AsSpan(0, 5), characters, out written);
		P("Base64 try", ok.ToString() + " " + written.ToString() + " " + new string(characters, 0, written) + " " + Convert.TryToBase64Chars(many.AsSpan(0, 30), characters, out written).ToString() + " " + written.ToString());
		Span<byte> decodedBytes = new byte[8];
		ok = Convert.TryFromBase64String("AAECAwQ=", decodedBytes, out written);
		string tried = ok.ToString() + " " + written.ToString() + " " + Hex(decodedBytes.Slice(0, written).ToArray());
		ok = Convert.TryFromBase64String("AAECAwQFBgcICQoLDA==", decodedBytes, out written);
		tried += " " + ok.ToString() + " " + written.ToString();
		ok = Convert.TryFromBase64String("AAEC*wQ=", decodedBytes, out written);
		tried += " " + ok.ToString() + " " + written.ToString();
		ok = Convert.TryFromBase64Chars(" AAEC\r\nAwQ= ".AsSpan(), decodedBytes, out written);
		tried += " " + ok.ToString() + " " + written.ToString();
		P("Base64 try from", tried);
		P("Base64 invalid", Hex(Convert.FromBase64String(" QUJD\r\n REVG ")) + " " + Hex(Convert.FromBase64String("")) + " " + Try(() => Hex(Convert.FromBase64String("QUJ"))) + " " + Try(() => Hex(Convert.FromBase64String("QU=D"))) + " " + Try(() => Hex(Convert.FromBase64String("QUJD!"))) + " " + Try(() => Hex(Convert.FromBase64String("=QUJ"))) + " " + Try(() => Hex(Convert.FromBase64String(null!))) + " " + Try(() => Convert.ToBase64String((byte[])null!)) + " " + Hex(Convert.FromBase64String("QQ==")) + " " + Hex(Convert.FromBase64String("QUI=")) + " " + Try(() => Hex(Convert.FromBase64String("QQ=")))  + " " + Try(() => Hex(Convert.FromBase64String("Q==="))));

		// hexadecimal
		P("hex", Convert.ToHexString(many, 30, 6) + " " + Convert.ToHexString(new byte[] { 0, 255, 16 }) + " " + Convert.ToHexString(many.AsSpan(1, 2)) + " [" + Convert.ToHexString(new byte[0]) + "] " + Hex(Convert.FromHexString("0aFF10")) + " " + Hex(Convert.FromHexString("")) + " " + Hex(Convert.FromHexString("abcd".AsSpan())) + " " + Try(() => Hex(Convert.FromHexString("abc"))) + " " + Try(() => Hex(Convert.FromHexString("zz"))) + " " + Try(() => Hex(Convert.FromHexString((string)null!))) + " " + Convert.ToHexStringLower(new byte[] { 0, 255, 16 }) + " " + Convert.ToHexStringLower(many.AsSpan(30, 3)));
	}

	private static unsafe void Bits()
	{
		Section("BitConverter");

		P("IsLittleEndian", BitConverter.IsLittleEndian);
		P("GetBytes", Hex(BitConverter.GetBytes(0x12345678)) + " " + Hex(BitConverter.GetBytes((short)0x1234)) + " " + Hex(BitConverter.GetBytes(0x123456789ABCDEF0L)) + " " + Hex(BitConverter.GetBytes((ushort)0xFFEE)) + " " + Hex(BitConverter.GetBytes(0xDEADBEEFu)) + " " + Hex(BitConverter.GetBytes(0xFEDCBA9876543210UL)) + " " + Hex(BitConverter.GetBytes(1.5f)) + " " + Hex(BitConverter.GetBytes(-2.5)) + " " + Hex(BitConverter.GetBytes(true)) + " " + Hex(BitConverter.GetBytes(false)) + " " + Hex(BitConverter.GetBytes('A')));

		byte[] bytes = { 0x10, 0x32, 0x54, 0x76, 0x98, 0xBA, 0xDC, 0xFE, 0x00, 0x00, 0xC0, 0x3F, 0x01 };
		P("To", BitConverter.ToInt16(bytes, 0).ToString("X") + " " + BitConverter.ToUInt16(bytes, 6).ToString("X") + " " + BitConverter.ToInt32(bytes, 1).ToString("X") + " " + BitConverter.ToUInt32(bytes, 4).ToString("X") + " " + BitConverter.ToInt64(bytes, 0).ToString("X") + " " + BitConverter.ToUInt64(bytes, 0).ToString() + " " + BitConverter.ToSingle(bytes, 8).ToString() + " " + BitConverter.ToDouble(bytes, 4).ToString("R") + " " + BitConverter.ToBoolean(bytes, 8).ToString() + " " + BitConverter.ToBoolean(bytes, 12).ToString() + " " + ((int)BitConverter.ToChar(bytes, 0)).ToString("X") + " " + BitConverter.ToInt32(bytes, 9).ToString("X"));
		ReadOnlySpan<byte> span = bytes;
		P("To span", BitConverter.ToInt16(span).ToString("X") + " " + BitConverter.ToUInt16(span.Slice(6)).ToString("X") + " " + BitConverter.ToInt32(span.Slice(1)).ToString("X") + " " + BitConverter.ToUInt32(span.Slice(4)).ToString("X") + " " + BitConverter.ToInt64(span).ToString("X") + " " + BitConverter.ToUInt64(span).ToString() + " " + BitConverter.ToSingle(span.Slice(8)).ToString() + " " + BitConverter.ToDouble(span.Slice(4)).ToString("R") + " " + BitConverter.ToBoolean(span.Slice(12)).ToString() + " " + ((int)BitConverter.ToChar(span)).ToString("X"));
		P("To errors", Try(() => BitConverter.ToInt32(bytes, 10).ToString()) + " " + Try(() => BitConverter.ToInt32(bytes, 13).ToString()) + " " + Try(() => BitConverter.ToInt32(bytes, -1).ToString()) + " " + Try(() => BitConverter.ToInt32(null!, 0).ToString()) + " " + Try(() => BitConverter.ToInt64(new byte[4], 0).ToString()) + " " + Try(() => BitConverter.ToInt16(new byte[1].AsSpan()).ToString()));
		P("bits", BitConverter.DoubleToInt64Bits(1.0).ToString("X") + " " + BitConverter.Int64BitsToDouble(0x4000000000000000).ToString() + " " + BitConverter.SingleToInt32Bits(1f).ToString("X") + " " + BitConverter.Int32BitsToSingle(0x40000000).ToString() + " " + BitConverter.DoubleToUInt64Bits(-1.0).ToString("X") + " " + BitConverter.UInt64BitsToDouble(0xC000000000000000).ToString() + " " + BitConverter.SingleToUInt32Bits(-1f).ToString("X") + " " + BitConverter.UInt32BitsToSingle(0xC0000000).ToString() + " " + BitConverter.DoubleToInt64Bits(double.NaN).ToString("X") + " " + BitConverter.SingleToInt32Bits(float.PositiveInfinity).ToString("X"));
		P("ToString", BitConverter.ToString(bytes) + " " + BitConverter.ToString(bytes, 10) + " " + BitConverter.ToString(bytes, 2, 3) + " [" + BitConverter.ToString(new byte[0]) + "] [" + BitConverter.ToString(bytes, 3, 0) + "] " + Try(() => BitConverter.ToString(bytes, 12, 2)) + " " + Try(() => BitConverter.ToString(null!)));

		byte[] buffer = new byte[8];
		Span<byte> destination = buffer;
		string results = BitConverter.TryWriteBytes(destination, 0x11223344).ToString() + " " + Hex(buffer);
		results += " " + BitConverter.TryWriteBytes(destination, (short)-2).ToString() + " " + Hex(buffer);
		results += " " + BitConverter.TryWriteBytes(destination, 1.0).ToString() + " " + Hex(buffer);
		results += " " + BitConverter.TryWriteBytes(destination.Slice(4), 1.0f).ToString() + " " + Hex(buffer);
		results += " " + BitConverter.TryWriteBytes(destination.Slice(5), 0x11223344).ToString() + " " + BitConverter.TryWriteBytes(destination.Slice(7), true).ToString() + " " + BitConverter.TryWriteBytes(destination, 'Z').ToString() + " " + BitConverter.TryWriteBytes(destination.Slice(2), 0xAABBCCDDu).ToString() + " " + BitConverter.TryWriteBytes(destination.Slice(6), (ushort)0xEEFF).ToString() + " " + Hex(buffer);
		results += " " + BitConverter.TryWriteBytes(destination, 0x0102030405060708L).ToString() + " " + BitConverter.TryWriteBytes(destination.Slice(1), 1UL).ToString() + " " + Hex(buffer);
		P("TryWriteBytes", results);
	}

	private static unsafe void Encodings()
	{
		Section("encodings");

		string sample = "h\u00E9\u20AC\uD83D\uDE00!";
		Encoding[] encodings = { Encoding.ASCII, Encoding.Latin1, Encoding.UTF8, Encoding.Unicode, Encoding.BigEndianUnicode, Encoding.UTF32 };
		for (int i = 0; i < encodings.Length; ++i)
		{
			Encoding encoding = encodings[i];
			byte[] encoded = encoding.GetBytes(sample);
			string decoded = encoding.GetString(encoded);
			P(encoding.WebName, encoding.CodePage.ToString() + " " + encoding.IsSingleByte.ToString() + " " + Hex(encoding.GetPreamble()) + " " + encoding.GetByteCount(sample).ToString() + " " + Hex(encoded) + " " + encoding.GetCharCount(encoded).ToString() + " " + Codes(decoded) + " " + encoding.GetMaxByteCount(10).ToString() + " " + encoding.GetMaxCharCount(10).ToString() + " " + encoding.GetMaxByteCount(0).ToString() + " " + encoding.GetMaxCharCount(0).ToString() + " " + encoding.GetMaxCharCount(1).ToString() + " " + encoding.GetByteCount("").ToString() + " " + encoding.GetString(new byte[0]).Length.ToString() + " " + encoding.Preamble.Length.ToString());

			// the overloads: parts of arrays, pointers and spans
			char[] chars = sample.ToCharArray();
			byte[] part = encoding.GetBytes(chars, 1, 2);
			byte[] buffer = new byte[40];
			int written = encoding.GetBytes(sample, 0, sample.Length, buffer, 3);
			int fromChars = encoding.GetBytes(chars, 0, 2, buffer, 30);
			char[] target = new char[10];
			int charCount = encoding.GetChars(encoded, 0, encoded.Length, target, 1);
			string overloads = Hex(part) + " " + Hex(encoding.GetBytes(chars)) + " " + encoding.GetByteCount(chars).ToString() + " " + encoding.GetByteCount(chars, 1, 2).ToString() + " " + encoding.GetByteCount(sample, 1, 2).ToString() + " " + Hex(encoding.GetBytes(sample, 1, 2)) + " " + written.ToString() + " " + fromChars.ToString() + " " + charCount.ToString() + " " + Codes(new string(target, 1, charCount)) + " " + Codes(new string(encoding.GetChars(encoded))) + " " + Codes(new string(encoding.GetChars(encoded, 0, part.Length == 0 ? 0 : 1))) + " " + encoding.GetCharCount(encoded, 0, encoded.Length).ToString() + " " + Codes(encoding.GetString(buffer, 3, written));

			fixed (char* charPointer = chars)
			fixed (byte* bytePointer = buffer)
			fixed (char* targetPointer = target)
			{
				int count = encoding.GetByteCount(charPointer, chars.Length);
				int bytesWritten = encoding.GetBytes(charPointer, chars.Length, bytePointer, buffer.Length);
				int charsNeeded = encoding.GetCharCount(bytePointer, bytesWritten);
				int charsWritten = encoding.GetChars(bytePointer, bytesWritten, targetPointer, target.Length);
				overloads += " | " + count.ToString() + " " + bytesWritten.ToString() + " " + charsNeeded.ToString() + " " + charsWritten.ToString() + " " + Codes(encoding.GetString(bytePointer, bytesWritten));
			}

			Span<byte> byteSpan = new byte[40];
			Span<char> charSpan = new char[10];
			int spanBytes = encoding.GetBytes(sample.AsSpan(), byteSpan);
			int spanChars = encoding.GetChars(byteSpan.Slice(0, spanBytes), charSpan);
			bool tried = encoding.TryGetBytes(sample.AsSpan(), byteSpan.Slice(0, 3), out int triedBytes);
			bool triedChars = encoding.TryGetChars(byteSpan.Slice(0, spanBytes), charSpan.Slice(0, 2), out int triedCharCount);
			overloads += " | " + spanBytes.ToString() + " " + spanChars.ToString() + " " + encoding.GetByteCount(sample.AsSpan()).ToString() + " " + encoding.GetCharCount(byteSpan.Slice(0, spanBytes)).ToString() + " " + Codes(encoding.GetString(byteSpan.Slice(0, spanBytes))) + " " + tried.ToString() + " " + triedBytes.ToString() + " " + triedChars.ToString() + " " + triedCharCount.ToString();
			overloads += " " + Try(() => encoding.GetBytes(sample, 0, sample.Length, new byte[2], 0).ToString()) + " " + Try(() => encoding.GetChars(encoded, 0, encoded.Length, new char[1], 0).ToString()) + " " + Try(() => encoding.GetBytes((string)null!).Length.ToString()) + " " + Try(() => encoding.GetString(null!)) + " " + Try(() => encoding.GetString(encoded, 1, encoded.Length));
			P(encoding.WebName + " overloads", overloads);
		}

		// invalid input
		P("ASCII invalid", Codes(Encoding.ASCII.GetString(new byte[] { 0x41, 0x80, 0xFF, 0x7F })) + " " + Hex(Encoding.ASCII.GetBytes("A\u0080\u00FF\u007F\uD83D\uDE00")));
		P("Latin1 all", Codes(Encoding.Latin1.GetString(new byte[] { 0x00, 0x7F, 0x80, 0xFF })) + " " + Hex(Encoding.Latin1.GetBytes("\u0000\u007F\u0080\u00FF\u20AC\uD800")));
		byte[][] invalid =
		{
			new byte[] { 0x80 }, new byte[] { 0xC3, 0x28 }, new byte[] { 0xE2, 0x82 }, new byte[] { 0xFF, 0x41 }, new byte[] { 0xC0, 0x80 }, new byte[] { 0xED, 0xA0, 0x80 },
			new byte[] { 0xF0, 0x9F, 0x41 }, new byte[] { 0xF4, 0x90, 0x80, 0x80 }, new byte[] { 0xE0, 0x80, 0x80 }, new byte[] { 0xF0, 0x9F, 0x98 }, new byte[] { 0x41, 0xC3 },
			new byte[] { 0xEF, 0xBB, 0xBF, 0x41 }, new byte[] { 0xF8, 0x88, 0x80, 0x80, 0x80 }, new byte[] { 0xE2, 0x28, 0xA1 }, new byte[] { 0xC2, 0xA9, 0xE2, 0x82, 0xAC, 0xF0, 0x9F, 0x98, 0x80 }
		};
		StringBuilder line = new StringBuilder();
		for (int i = 0; i < invalid.Length; ++i)
		{
			string decoded = Encoding.UTF8.GetString(invalid[i]);
			line.Append(Codes(decoded)).Append(" (").Append(Encoding.UTF8.GetCharCount(invalid[i])).Append("); ");
		}
		P("UTF-8 invalid", line.ToString());
		P("UTF-8 surrogates", Hex(Encoding.UTF8.GetBytes("\uD800")) + " " + Hex(Encoding.UTF8.GetBytes("a\uDC00b")) + " " + Hex(Encoding.UTF8.GetBytes("\uD83Dx")) + " " + Hex(Encoding.UTF8.GetBytes("\uDE00\uD83D")) + " " + Encoding.UTF8.GetByteCount("\uD800").ToString() + " " + Encoding.UTF8.GetByteCount("\u007F\u0080\u07FF\u0800\uFFFF").ToString());
		P("UTF-16 invalid", Codes(Encoding.Unicode.GetString(new byte[] { 0x41, 0x00, 0x42 })) + " " + Codes(Encoding.Unicode.GetString(new byte[] { 0x00, 0xD8, 0x41, 0x00 })) + " " + Codes(Encoding.Unicode.GetString(new byte[] { 0x00, 0xDC })) + " " + Codes(Encoding.BigEndianUnicode.GetString(new byte[] { 0xD8, 0x3D, 0xDE, 0x00, 0x00 })) + " " + Hex(Encoding.Unicode.GetBytes("\uD800a")) + " " + Hex(Encoding.BigEndianUnicode.GetBytes("a\uDC00")));
		P("UTF-32 invalid", Codes(Encoding.UTF32.GetString(new byte[] { 0x41, 0x00, 0x00, 0x00, 0x42, 0x00 })) + " " + Codes(Encoding.UTF32.GetString(new byte[] { 0x00, 0x00, 0x11, 0x00 })) + " " + Codes(Encoding.UTF32.GetString(new byte[] { 0x00, 0xD8, 0x00, 0x00 })) + " " + Hex(Encoding.UTF32.GetBytes("\uD800a")));

		// the encodings themselves
		P("preambles", Hex(new UTF8Encoding(false).GetPreamble()) + " " + Hex(new UTF8Encoding(true).GetPreamble()) + " " + Hex(new UTF8Encoding().GetPreamble()) + " " + Hex(new UnicodeEncoding().GetPreamble()) + " " + Hex(new UnicodeEncoding(true, true).GetPreamble()) + " " + Hex(new UnicodeEncoding(false, false).GetPreamble()) + " " + Hex(new UTF32Encoding().GetPreamble()) + " " + Hex(new UTF32Encoding(true, true).GetPreamble()) + " " + Hex(new UTF32Encoding(false, false).GetPreamble()) + " " + Hex(new ASCIIEncoding().GetPreamble()) + " " + Hex(Encoding.Default.GetPreamble()));
		P("lookup", Encoding.GetEncoding("utf-8").CodePage.ToString() + " " + Encoding.GetEncoding("UTF-8").WebName + " " + Encoding.GetEncoding("us-ascii").CodePage.ToString() + " " + Encoding.GetEncoding("utf-16").CodePage.ToString() + " " + Encoding.GetEncoding("utf-16BE").CodePage.ToString() + " " + Encoding.GetEncoding("utf-32").CodePage.ToString() + " " + Encoding.GetEncoding("iso-8859-1").CodePage.ToString() + " " + Encoding.GetEncoding(1200).WebName + " " + Encoding.GetEncoding(65001).WebName + " " + Encoding.GetEncoding(20127).WebName + " " + Encoding.GetEncoding(28591).WebName + " " + Encoding.GetEncoding(1201).WebName + " " + Encoding.GetEncoding(12000).WebName + " " + Try(() => Encoding.GetEncoding("nope").WebName) + " " + Try(() => Encoding.GetEncoding(-1).WebName) + " " + Encoding.Default.CodePage.ToString() + " " + Encoding.Default.WebName);
		P("names", Encoding.UTF8.EncodingName + " | " + Encoding.ASCII.EncodingName + " | " + Encoding.Unicode.EncodingName + " | " + Encoding.BigEndianUnicode.EncodingName + " | " + Encoding.UTF32.EncodingName + " | " + Encoding.Latin1.EncodingName + " | " + Encoding.UTF8.BodyName + " " + Encoding.UTF8.HeaderName);
		P("convert", Hex(Encoding.Convert(Encoding.UTF8, Encoding.Unicode, new byte[] { 0x41, 0xC3, 0xA9 })) + " " + Hex(Encoding.Convert(Encoding.Unicode, Encoding.UTF8, new byte[] { 0xAC, 0x20, 0x41, 0x00 }, 0, 2)) + " " + Hex(Encoding.Convert(Encoding.Latin1, Encoding.ASCII, new byte[] { 0x41, 0xE9 })));
		P("same", object.ReferenceEquals(Encoding.UTF8, Encoding.UTF8).ToString() + " " + object.ReferenceEquals(Encoding.ASCII, Encoding.ASCII).ToString() + " " + object.ReferenceEquals(Encoding.Unicode, Encoding.Unicode).ToString());
	}

	private static void Guids()
	{
		Section("Guid");

		Guid guid = new Guid("00112233-4455-6677-8899-aabbccddeeff");
		P("ToString", guid.ToString() + " " + guid.ToString("N") + " " + guid.ToString("D") + " " + guid.ToString("B") + " " + guid.ToString("P") + " " + guid.ToString("X") + " " + guid.ToString("n") + " " + guid.ToString("b") + " " + guid.ToString(null) + " " + guid.ToString("") + " " + guid.ToString("D", CultureInfo.InvariantCulture) + " " + Try(() => guid.ToString("Q")) + " " + Try(() => guid.ToString("DD")));
		P("bytes", Hex(guid.ToByteArray()) + " " + new Guid(guid.ToByteArray()).ToString() + " " + new Guid(new ReadOnlySpan<byte>(guid.ToByteArray())).ToString() + " " + Try(() => new Guid(new byte[15]).ToString()) + " " + Try(() => new Guid((byte[])null!).ToString()));
		Span<byte> destination = new byte[16];
		P("TryWriteBytes", guid.TryWriteBytes(destination).ToString() + " " + Hex(destination.ToArray()) + " " + guid.TryWriteBytes(destination.Slice(1)).ToString());
		P("ctors", new Guid(0x00112233, 0x4455, 0x6677, 0x88, 0x99, 0xaa, 0xbb, 0xcc, 0xdd, 0xee, 0xff).ToString() + " " + new Guid(0xfedcba98u, 0x7654, 0x3210, 1, 2, 3, 4, 5, 6, 7, 8).ToString() + " " + new Guid(-1, -2, -3, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }).ToString() + " " + new Guid(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11).ToString("X") + " " + new Guid().ToString() + " " + Guid.Empty.ToString("N") + " " + default(Guid).Equals(Guid.Empty).ToString() + " " + Try(() => new Guid(1, 2, 3, new byte[7]).ToString()) + " " + Try(() => new Guid(1, 2, 3, null!).ToString()) + " " + Try(() => new Guid((string)null!).ToString()));

		string[] texts =
		{
			"00112233445566778899aabbccddeeff", "00112233-4455-6677-8899-aabbccddeeff", "{00112233-4455-6677-8899-aabbccddeeff}", "(00112233-4455-6677-8899-aabbccddeeff)",
			"{0x00112233,0x4455,0x6677,{0x88,0x99,0xaa,0xbb,0xcc,0xdd,0xee,0xff}}", "00112233-4455-6677-8899-AABBCCDDEEFF", "  00112233-4455-6677-8899-aabbccddeeff  ",
			"", "xyz", "00112233-4455-6677-8899-aabbccddeef", "00112233-4455-6677-8899-aabbccddeefff", "0011223344556677-8899aabbccddeeff", "{00112233-4455-6677-8899-aabbccddeeff)",
			"00112233-4455-6677-8899-aabbccddeefg", "{00112233445566778899aabbccddeeff}", "00112233-4455-6677-8899aabbccddeeff", "{0x1,0x2,0x3,{0x4,0x5,0x6,0x7,0x8,0x9,0xa,0xb}}"
		};
		for (int i = 0; i < texts.Length; ++i)
		{
			string text = texts[i];
			bool ok = Guid.TryParse(text, out Guid parsed);
			string result = ok.ToString() + " " + parsed.ToString("N") + " " + Try(() => Guid.Parse(text).ToString()) + " " + Try(() => new Guid(text).ToString("B"));
			result += " " + Guid.TryParseExact(text, "N", out parsed).ToString() + Guid.TryParseExact(text, "D", out parsed).ToString() + Guid.TryParseExact(text, "B", out parsed).ToString() + Guid.TryParseExact(text, "P", out parsed).ToString() + Guid.TryParseExact(text, "X", out parsed).ToString();
			P("'" + text + "'", result);
		}
		P("parse more", Guid.Parse("00112233-4455-6677-8899-aabbccddeeff".AsSpan()).ToString("N") + " " + Guid.TryParse("00112233445566778899aabbccddeeff".AsSpan(), out Guid fromSpan).ToString() + " " + fromSpan.ToString() + " " + Guid.ParseExact("00112233445566778899aabbccddeeff", "N").ToString() + " " + Try(() => Guid.ParseExact("00112233445566778899aabbccddeeff", "D").ToString()) + " " + Try(() => Guid.ParseExact("00112233445566778899aabbccddeeff", "Q").ToString()) + " " + Try(() => Guid.Parse((string)null!).ToString()) + " " + Guid.TryParse((string?)null, out fromSpan).ToString() + " " + Guid.Parse("00112233-4455-6677-8899-aabbccddeeff", CultureInfo.InvariantCulture).ToString("N") + " " + Guid.TryParseExact("x", "Q", out fromSpan).ToString() + " " + Guid.TryParseExact(null, "N", out fromSpan).ToString());

		Guid same = Guid.Parse("00112233445566778899AABBCCDDEEFF");
		Guid other = new Guid("00112233-4455-6677-8899-aabbccddef00");
		Guid first = new Guid("80000000-0000-0000-0000-000000000000");
		Guid second = new Guid("7fffffff-ffff-ffff-ffff-ffffffffffff");
		Guid third = new Guid("00000000-8000-0000-0000-000000000000");
		Guid fourth = new Guid("00000000-7fff-ffff-ffff-ffffffffffff");
		P("equality", (guid == same).ToString() + " " + (guid != same).ToString() + " " + (guid == other).ToString() + " " + guid.Equals(same).ToString() + " " + guid.Equals((object)same).ToString() + " " + guid.Equals((object)"x").ToString() + " " + guid.Equals(null).ToString() + " " + (guid.GetHashCode() == same.GetHashCode()).ToString() + " " + Guid.Empty.GetHashCode().ToString() + " " + guid.GetHashCode().ToString("X8"));
		P("order", guid.CompareTo(same).ToString() + " " + guid.CompareTo(other).ToString() + " " + other.CompareTo(guid).ToString() + " " + first.CompareTo(second).ToString() + " " + third.CompareTo(fourth).ToString() + " " + guid.CompareTo(Guid.Empty).ToString() + " " + guid.CompareTo((object)other).ToString() + " " + guid.CompareTo(null).ToString() + " " + Try(() => guid.CompareTo((object)5).ToString()) + " " + (guid < other).ToString() + " " + (guid <= same).ToString() + " " + (guid > other).ToString() + " " + (first >= second).ToString());

		char[] buffer = new char[40];
		Span<char> span = buffer;
		bool formatted = guid.TryFormat(span, out int written, "B");
		P("TryFormat", formatted.ToString() + " " + written.ToString() + " " + new string(span.Slice(0, written)) + " " + guid.TryFormat(span.Slice(0, 10), out written).ToString() + " " + written.ToString());
		P("formatted", string.Format("{0} {0:N} {0,40:P}|", guid) + " " + $"{guid:B} {guid,-38}|");

		// new identifiers: only what holds for all of them
		Guid one = Guid.NewGuid();
		Guid two = Guid.NewGuid();
		string oneText = one.ToString();
		P("NewGuid", (one != Guid.Empty).ToString() + " " + (one != two).ToString() + " " + (oneText[14] == '4').ToString() + " " + ("89ab".IndexOf(oneText[19]) >= 0).ToString() + " " + (Guid.Parse(oneText) == one).ToString() + " " + oneText.Length.ToString());
	}

	private static void Dates()
	{
		Section("DateTime");

		DateTime date = new DateTime(2024, 2, 29, 13, 5, 9, 123);
		P("parts", date.Year.ToString() + " " + date.Month.ToString() + " " + date.Day.ToString() + " " + date.Hour.ToString() + " " + date.Minute.ToString() + " " + date.Second.ToString() + " " + date.Millisecond.ToString() + " " + date.Microsecond.ToString() + " " + date.Nanosecond.ToString() + " " + ((int)date.DayOfWeek).ToString() + " " + date.DayOfYear.ToString() + " " + date.Ticks.ToString() + " " + ((int)date.Kind).ToString() + " " + date.TimeOfDay.ToString() + " " + date.Date.ToString() + " " + date.Date.Ticks.ToString());
		P("ToString", date.ToString() + " | " + date.ToString(CultureInfo.InvariantCulture) + " | " + date.ToShortDateString() + " | " + date.ToLongDateString() + " | " + date.ToShortTimeString() + " | " + date.ToLongTimeString());

		string[] formats =
		{
			"d", "D", "t", "T", "f", "F", "g", "G", "M", "m", "Y", "y", "s", "u", "o", "O", "R", "r", "",
			"yyyy-MM-dd HH:mm:ss.fff", "yy M d H m s", "ddd dddd MMM MMMM", "hh:mm tt", "h:m t", "%d", "%M", "%y", "%h", "%H", "%t", "%f", "%F", "'lit' yyyy \"quoted d\"",
			"\\y\\yyyyy", "fffffff", "ffffff f ff", "FFF", "ss.FFFFFFF", "yyyyy", "yyy", "y yy", "gg g", "dd/MM/yyyy", "HH:mm:ss", "MM-dd", "dddd, MMMM d, yyyy h:mm:ss tt", "yyyyMMddTHHmmssfff",
			"K", "yyyy'-'MM'-'dd'T'HH':'mm':'ss.fffK", "[d]", "d.M.yy", "x", "Z", "%", "'open", "ffffffff", "\\", "dddddd MMMMMM"
		};
		for (int i = 0; i < formats.Length; ++i)
		{
			string format = formats[i];
			P("[" + format + "]", Try(() => date.ToString(format, CultureInfo.InvariantCulture)) + " | " + Try(() => new DateTime(2001, 1, 2, 0, 7, 0).ToString(format)) + " | " + Try(() => new DateTime(1999, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc).ToString(format)));
		}

		DateTime utc = new DateTime(2020, 6, 15, 12, 0, 0, DateTimeKind.Utc);
		P("kind", ((int)utc.Kind).ToString() + " " + utc.ToString("zzz zz %z K") + " " + utc.ToString("o") + " " + utc.ToString("u") + " " + utc.ToString("R") + " " + (utc.ToUniversalTime() == utc).ToString() + " " + ((int)utc.ToUniversalTime().Kind).ToString() + " " + ((int)utc.ToLocalTime().Kind).ToString() + " " + ((int)DateTime.SpecifyKind(utc, DateTimeKind.Local).Kind).ToString() + " " + DateTime.SpecifyKind(utc, DateTimeKind.Unspecified).ToString("o") + " " + ((int)utc.Date.Kind).ToString() + " " + ((int)utc.AddDays(1).Kind).ToString() + " " + ((int)new DateTime(5, DateTimeKind.Local).Kind).ToString() + " " + utc.ToString("U"));

		// arithmetic
		P("Add", date.AddDays(1).ToString() + " | " + date.AddDays(-0.5).ToString() + " | " + date.AddDays(366).ToString() + " | " + date.AddHours(25).ToString() + " | " + date.AddMinutes(-66).ToString() + " | " + date.AddSeconds(86400).ToString() + " | " + date.AddMilliseconds(1.5).ToString("o") + " | " + date.AddMicroseconds(2).ToString("o") + " | " + date.AddTicks(7).ToString("o") + " | " + date.Add(new TimeSpan(1, 2, 3, 4)).ToString() + " | " + date.Add(TimeSpan.FromHours(-14)).ToString());
		P("AddMonths", date.AddMonths(1).ToString("d") + " " + date.AddMonths(12).ToString("d") + " " + date.AddMonths(-13).ToString("d") + " " + date.AddMonths(-2).ToString("d") + " " + date.AddMonths(0).ToString("d") + " " + new DateTime(2023, 1, 31).AddMonths(1).ToString("d") + " " + new DateTime(2023, 12, 31).AddMonths(2).ToString("d") + " " + new DateTime(2023, 3, 31).AddMonths(-1).ToString("d") + " " + new DateTime(2023, 1, 15).AddMonths(-1).ToString("d") + " " + new DateTime(2023, 1, 15).AddMonths(-25).ToString("d") + " " + date.AddYears(1).ToString("d") + " " + date.AddYears(4).ToString("d") + " " + date.AddYears(-24).ToString("d") + " " + Try(() => date.AddYears(8000).ToString()) + " " + Try(() => date.AddMonths(200000).ToString()) + " " + Try(() => date.AddYears(-3000).ToString()));
		P("Subtract", (date - new DateTime(2024, 1, 1)).ToString() + " " + date.Subtract(new DateTime(2025, 1, 1)).ToString() + " " + date.Subtract(TimeSpan.FromDays(60)).ToString() + " " + (date - TimeSpan.FromMinutes(5.5)).ToString() + " " + (date + TimeSpan.FromSeconds(51)).ToString() + " " + (new DateTime(2000, 1, 1) - new DateTime(1900, 1, 1)).TotalDays.ToString());
		P("errors", Try(() => new DateTime(2023, 2, 29).ToString()) + " " + Try(() => new DateTime(2023, 13, 1).ToString()) + " " + Try(() => new DateTime(0, 1, 1).ToString()) + " " + Try(() => new DateTime(2023, 1, 1, 24, 0, 0).ToString()) + " " + Try(() => new DateTime(2023, 1, 1, 0, 60, 0).ToString()) + " " + Try(() => new DateTime(2023, 1, 1, 0, 0, 0, 1000).ToString()) + " " + Try(() => new DateTime(-1).ToString()) + " " + Try(() => new DateTime(long.MaxValue).ToString()) + " " + Try(() => DateTime.MaxValue.AddTicks(1).ToString()) + " " + Try(() => DateTime.MinValue.AddDays(-1).ToString()) + " " + Try(() => new DateTime(0, (DateTimeKind)5).ToString()) + " " + Try(() => DateTime.DaysInMonth(2023, 13).ToString()) + " " + Try(() => DateTime.IsLeapYear(0).ToString()) + " " + Try(() => date.AddDays(1e10).ToString()));

		// comparison
		DateTime earlier = new DateTime(2024, 2, 29);
		DateTime sameMoment = new DateTime(date.Ticks, DateTimeKind.Utc);
		P("compare", (date > earlier).ToString() + " " + (date < earlier).ToString() + " " + (date >= sameMoment).ToString() + " " + (date <= earlier).ToString() + " " + (date == sameMoment).ToString() + " " + (date != earlier).ToString() + " " + date.CompareTo(earlier).ToString() + " " + earlier.CompareTo(date).ToString() + " " + date.CompareTo(sameMoment).ToString() + " " + DateTime.Compare(earlier, date).ToString() + " " + date.Equals(sameMoment).ToString() + " " + date.Equals((object)sameMoment).ToString() + " " + date.Equals((object)"x").ToString() + " " + DateTime.Equals(date, earlier).ToString() + " " + date.CompareTo((object)earlier).ToString() + " " + date.CompareTo(null).ToString() + " " + Try(() => date.CompareTo((object)5).ToString()) + " " + (date.GetHashCode() == sameMoment.GetHashCode()).ToString());

		// the calendar
		P("calendar", DateTime.DaysInMonth(2024, 2).ToString() + " " + DateTime.DaysInMonth(2023, 2).ToString() + " " + DateTime.DaysInMonth(1900, 2).ToString() + " " + DateTime.DaysInMonth(2000, 2).ToString() + " " + DateTime.DaysInMonth(2023, 4).ToString() + " " + DateTime.DaysInMonth(2023, 12).ToString() + " " + DateTime.IsLeapYear(2024).ToString() + " " + DateTime.IsLeapYear(1900).ToString() + " " + DateTime.IsLeapYear(2000).ToString() + " " + DateTime.IsLeapYear(2023).ToString());
		P("limits", DateTime.MinValue.ToString("o") + " " + DateTime.MaxValue.ToString("o") + " " + DateTime.UnixEpoch.ToString("o") + " " + DateTime.MinValue.Ticks.ToString() + " " + DateTime.MaxValue.Ticks.ToString() + " " + DateTime.UnixEpoch.Ticks.ToString() + " " + ((int)DateTime.MinValue.DayOfWeek).ToString() + " " + ((int)DateTime.MaxValue.DayOfWeek).ToString() + " " + ((int)DateTime.UnixEpoch.Kind).ToString() + " " + ((int)DateTime.MaxValue.Kind).ToString() + " " + default(DateTime).ToString() + " " + new DateTime(9999, 12, 31).DayOfYear.ToString() + " " + new DateTime(2023, 12, 31).DayOfYear.ToString() + " " + new DateTime(1, 1, 1).Ticks.ToString() + " " + new DateTime(630822816000000000).ToString("s"));

		long checksum = 0;
		DateTime walker = new DateTime(1583, 1, 1);
		for (int i = 0; i < 4000; ++i)
		{
			checksum += (walker.Year * 10000 + walker.Month * 100 + walker.Day) * (long)((int)walker.DayOfWeek + 1) + walker.DayOfYear;
			DateTime rebuilt = new DateTime(walker.Year, walker.Month, walker.Day);
			if (rebuilt != walker) checksum = -1;
			walker = walker.AddDays(41);
		}
		P("walk", checksum.ToString() + " " + walker.ToString("yyyy-MM-dd ddd"));

		P("formatted", string.Format("{0:yyyy-MM-dd} {0:HH:mm} {0}", date) + " " + $"{date:dd.MM.yyyy} {date:t} {date,22}|" + " " + new StringBuilder().Append(date).ToString());
		char[] buffer = new char[32];
		Span<char> span = buffer;
		bool ok = date.TryFormat(span, out int written, "yyyy/MM/dd", CultureInfo.InvariantCulture);
		P("TryFormat", ok.ToString() + " " + written.ToString() + " " + new string(span.Slice(0, written)) + " " + date.TryFormat(span.Slice(0, 5), out written).ToString() + " " + written.ToString());

		// the clock: only what is always true
		DateTime utcNow = DateTime.UtcNow;
		DateTime now = DateTime.Now;
		DateTime utcLater = DateTime.UtcNow;
		TimeSpan offset = now - utcNow;
		P("clock", (utcNow.Year >= 2024).ToString() + " " + ((int)utcNow.Kind).ToString() + " " + ((int)now.Kind).ToString() + " " + (offset > TimeSpan.FromHours(-15) && offset < TimeSpan.FromHours(15)).ToString() + " " + (DateTime.Today.TimeOfDay == TimeSpan.Zero).ToString() + " " + ((utcLater - utcNow).Duration() < TimeSpan.FromMinutes(5)).ToString() + " " + (DateTime.Today <= DateTime.Now).ToString() + " " + ((now.ToUniversalTime() - utcNow).Duration() < TimeSpan.FromMinutes(5)).ToString() + " " + ((utcNow.ToLocalTime() - now).Duration() < TimeSpan.FromMinutes(5)).ToString() + " " + (now.ToLocalTime() == now).ToString());
	}

	private static void TimeSpans()
	{
		Section("TimeSpan");

		TimeSpan[] values =
		{
			TimeSpan.Zero, new TimeSpan(1, 2, 3, 4, 5), new TimeSpan(0, 0, 3, 4), TimeSpan.FromSeconds(1.5), -new TimeSpan(1, 2, 3, 4, 5), TimeSpan.FromDays(0.5), new TimeSpan(12, 0, 0),
			new TimeSpan(7), TimeSpan.FromMilliseconds(-1), new TimeSpan(100, 23, 59, 59, 999), TimeSpan.MaxValue, TimeSpan.MinValue, TimeSpan.FromHours(9)
		};
		string[] formats = { null!, "", "c", "t", "T", "g", "G", "x", "cc" };
		for (int f = 0; f < formats.Length; ++f)
		{
			string? format = formats[f];
			StringBuilder line = new StringBuilder();
			for (int v = 0; v < values.Length; ++v)
			{
				TimeSpan value = values[v];
				if (v != 0) line.Append(" | ");
				line.Append(Try(() => value.ToString(format, CultureInfo.InvariantCulture)));
			}
			P("[" + (format ?? "null") + "]", line.ToString());
		}

		TimeSpan span = TimeSpan.FromSeconds(10);
		P("scale", (span * 1.5).ToString() + " " + (1.5 * span).ToString() + " " + (span / 4).ToString() + " " + (span / TimeSpan.FromSeconds(4)).ToString() + " " + span.Multiply(0.1).ToString() + " " + span.Divide(3).ToString() + " " + span.Divide(TimeSpan.FromMinutes(1)).ToString("F6") + " " + (new TimeSpan(3) * 0.5).Ticks.ToString() + " " + (new TimeSpan(5) * 0.5).Ticks.ToString() + " " + (new TimeSpan(5) / 2).Ticks.ToString() + " " + Try(() => (span * double.NaN).ToString()) + " " + Try(() => (TimeSpan.MaxValue * 2).ToString()) + " " + Try(() => (span / 0).ToString()));
		P("compare", span.CompareTo((object)TimeSpan.FromSeconds(5)).ToString() + " " + span.CompareTo(null).ToString() + " " + Try(() => span.CompareTo((object)5).ToString()) + " " + span.ToString("g") + " " + string.Format("{0} {0:g} {0,12:G}|", span) + " " + $"{span:c} {span,-10}|");
		char[] buffer = new char[20];
		Span<char> destination = buffer;
		bool ok = span.TryFormat(destination, out int written, "G");
		P("TryFormat", ok.ToString() + " " + written.ToString() + " " + new string(destination.Slice(0, written)) + " " + span.TryFormat(destination.Slice(0, 3), out written).ToString() + " " + written.ToString());
	}

	private static void Cultures()
	{
		Section("globalization");

		CultureInfo invariant = CultureInfo.InvariantCulture;
		P("invariant", invariant.Name.Length.ToString() + " " + invariant.TwoLetterISOLanguageName + " " + invariant.LCID.ToString() + " " + invariant.IsReadOnly.ToString() + " " + object.ReferenceEquals(invariant, CultureInfo.InvariantCulture).ToString() + " " + invariant.Equals(CultureInfo.InvariantCulture).ToString() + " " + CultureInfo.CurrentCulture.Name.Length.ToString() + " " + CultureInfo.CurrentUICulture.Name.Length.ToString() + " " + invariant.ToString().Length.ToString() + " " + invariant.EnglishName + " " + object.ReferenceEquals(invariant.Parent, invariant).ToString());

		NumberFormatInfo numbers = NumberFormatInfo.InvariantInfo;
		P("numbers", numbers.NumberDecimalSeparator + " " + numbers.NumberGroupSeparator + " " + numbers.NegativeSign + " " + numbers.PositiveSign + " " + numbers.NaNSymbol + " " + numbers.PositiveInfinitySymbol + " " + numbers.NegativeInfinitySymbol + " " + ((int)numbers.CurrencySymbol[0]).ToString() + " " + numbers.PercentSymbol + " " + ((int)numbers.PerMilleSymbol[0]).ToString() + " " + numbers.NumberDecimalDigits.ToString() + " " + numbers.CurrencyDecimalDigits.ToString() + " " + numbers.PercentDecimalDigits.ToString() + " " + numbers.NumberGroupSizes[0].ToString() + " " + numbers.NumberNegativePattern.ToString() + " " + numbers.PercentPositivePattern.ToString() + " " + numbers.PercentNegativePattern.ToString() + " " + numbers.CurrencyPositivePattern.ToString() + " " + numbers.CurrencyNegativePattern.ToString() + " " + numbers.CurrencyDecimalSeparator + " " + numbers.CurrencyGroupSeparator + " " + numbers.PercentDecimalSeparator + " " + numbers.PercentGroupSeparator + " " + numbers.IsReadOnly.ToString() + " " + numbers.NativeDigits.Length.ToString());
		P("instances", NumberFormatInfo.CurrentInfo.NumberDecimalSeparator + " " + NumberFormatInfo.GetInstance(null).NumberGroupSeparator + " " + NumberFormatInfo.GetInstance(invariant).NegativeSign + " " + invariant.NumberFormat.NumberDecimalSeparator + " " + CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator + " " + object.ReferenceEquals(invariant.NumberFormat, NumberFormatInfo.InvariantInfo).ToString());

		TextInfo text = invariant.TextInfo;
		P("text", text.ToUpper("abc xyz") + " " + text.ToLower("ABC XYZ") + " " + text.ToUpper('a').ToString() + " " + text.ToLower('A').ToString() + " " + text.ToTitleCase("hello wORLD of text") + " " + text.ListSeparator + " " + text.IsReadOnly.ToString() + " " + text.IsRightToLeft.ToString() + " " + text.CultureName.Length.ToString());
		P("providers", 1234.5.ToString("N2", invariant) + " " + 1234.5.ToString("N2", numbers) + " " + 1234.ToString("N0", CultureInfo.CurrentCulture) + " " + 0.5.ToString("P0", NumberFormatInfo.CurrentInfo) + " " + double.Parse("1,234.5", invariant).ToString(invariant) + " " + int.Parse("-5", numbers).ToString(numbers) + " " + "abc".ToUpper(invariant) + " " + (-1234.5).ToString(null, invariant));
		P("enums", ((int)NumberStyles.Float).ToString() + " " + ((int)NumberStyles.Any).ToString() + " " + ((int)NumberStyles.HexNumber).ToString() + " " + ((int)NumberStyles.Number).ToString() + " " + ((int)NumberStyles.Integer).ToString() + " " + ((int)NumberStyles.Currency).ToString() + " " + ((int)NumberStyles.AllowExponent).ToString() + " " + ((int)StringComparison.OrdinalIgnoreCase).ToString() + " " + ((int)StringComparison.InvariantCulture).ToString() + " " + ((int)StringSplitOptions.TrimEntries).ToString() + " " + ((int)UnicodeCategory.OtherNotAssigned).ToString() + " " + ((int)UnicodeCategory.UppercaseLetter).ToString() + " " + ((int)MidpointRounding.ToPositiveInfinity).ToString() + " " + ((int)DateTimeKind.Local).ToString() + " " + ((int)DayOfWeek.Saturday).ToString() + " " + ((int)Base64FormattingOptions.InsertLineBreaks).ToString());
	}
}
