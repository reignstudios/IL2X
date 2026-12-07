using System;
using System.Buffers.Text;
using System.IO;
using System.Security.Cryptography;
using System.Text;

// Hash functions, message authentication codes, keys made of passwords, random numbers of the system and
// base64url: what a JSON Web Signature is made of. Everything printed is the same on every run.

internal static class Program
{
	private static int Main()
	{
		Hashes();
		Pieces();
		Hmacs();
		Passwords();
		RandomNumbers();
		UrlBase64();
		WebSignature();
		return 0;
	}

	private static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();

	private static byte[] Pattern(int length)
	{
		var bytes = new byte[length];
		for (int i = 0; i != length; ++i) bytes[i] = (byte)(i * 7 + 3);
		return bytes;
	}

	private static void Hashes()
	{
		Console.WriteLine("-- hashes --");
		string[] texts = { "", "abc", "The quick brown fox jumps over the lazy dog", "abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq" };
		foreach (string text in texts)
		{
			byte[] data = Encoding.UTF8.GetBytes(text);
			Console.WriteLine("\"" + (text.Length > 20 ? text.Substring(0, 20) + "..." : text) + "\"");
			Console.WriteLine("  md5    " + Hex(MD5.HashData(data)));
			Console.WriteLine("  sha1   " + Hex(SHA1.HashData(data)));
			Console.WriteLine("  sha256 " + Hex(SHA256.HashData(data)));
			Console.WriteLine("  sha384 " + Hex(SHA384.HashData(data)));
			Console.WriteLine("  sha512 " + Hex(SHA512.HashData(data)));
		}

		// lengths around the ends of blocks, where the padding changes shape
		int[] lengths = { 1, 55, 56, 57, 63, 64, 65, 111, 112, 113, 119, 120, 127, 128, 129, 1000, 4096, 100000 };
		foreach (int length in lengths)
		{
			byte[] data = Pattern(length);
			Console.WriteLine(length + ": " + Hex(MD5.HashData(data)).Substring(0, 16) + " " + Hex(SHA1.HashData(data)).Substring(0, 16) + " " + Hex(SHA256.HashData(data)).Substring(0, 16)
				+ " " + Hex(SHA384.HashData(data)).Substring(0, 16) + " " + Hex(SHA512.HashData(data)).Substring(0, 16));
		}

		Console.WriteLine("sizes: " + MD5.HashSizeInBytes + " " + SHA1.HashSizeInBytes + " " + SHA256.HashSizeInBytes + " " + SHA384.HashSizeInBytes + " " + SHA512.HashSizeInBytes
			+ " " + SHA256.HashSizeInBits + " " + SHA256.Create().HashSize + " " + SHA512.Create().HashSize);

		// into memory of the caller
		Span<byte> destination = stackalloc byte[40];
		int written = SHA256.HashData(Encoding.ASCII.GetBytes("abc"), destination);
		Console.WriteLine("span: " + written + " " + Hex(destination.Slice(0, written).ToArray()) + " " + SHA256.TryHashData(new byte[3], destination.Slice(0, 31), out int none) + " " + none
			+ " " + SHA1.TryHashData(new byte[3], destination, out int some) + " " + some);
		try
		{
			SHA256.HashData(new byte[3], destination.Slice(0, 8));
		}
		catch (ArgumentException)
		{
			Console.WriteLine("short destination: ArgumentException");
		}

		try
		{
			SHA256.HashData((byte[])null!);
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("null data: ArgumentNullException");
		}

		Console.WriteLine("by name: " + Hex(CryptographicOperations.HashData(HashAlgorithmName.SHA256, Encoding.ASCII.GetBytes("abc"))).Substring(0, 16)
			+ " " + Hex(CryptographicOperations.HashData(HashAlgorithmName.MD5, Encoding.ASCII.GetBytes("abc"))) + " " + HashAlgorithmName.SHA384.Name + " " + (HashAlgorithmName.SHA1 == new HashAlgorithmName("SHA1")));
	}

	private static void Pieces()
	{
		Console.WriteLine("-- pieces --");
		byte[] data = Pattern(1000);
		string expected = Hex(SHA256.HashData(data));

		using (SHA256 sha = SHA256.Create())
		{
			Console.WriteLine("whole: " + (Hex(sha.ComputeHash(data)) == expected) + " " + (Hex(sha.ComputeHash(data, 0, 1000)) == expected) + " " + (Hex(sha.ComputeHash(data, 10, 100)) == Hex(SHA256.HashData(data.AsSpan(10, 100))))
				+ " " + (Hex(sha.ComputeHash(new MemoryStream(data))) == expected) + " " + (Hex(sha.Hash!) == expected));

			// in pieces of sizes that do not fit the blocks
			int position = 0;
			int step = 1;
			while (data.Length - position > step)
			{
				sha.TransformBlock(data, position, step, null, 0);
				position += step;
				step = step * 3 % 97 + 1;
			}
			sha.TransformFinalBlock(data, position, data.Length - position);
			Console.WriteLine("blocks: " + (Hex(sha.Hash!) == expected));

			Span<byte> destination = stackalloc byte[32];
			Console.WriteLine("try: " + sha.TryComputeHash(data, destination, out int written) + " " + written + " " + (Hex(destination.ToArray()) == expected)
				+ " " + sha.TryComputeHash(data, destination.Slice(1), out written) + " " + written);
		}

		using (IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA512))
		{
			hash.AppendData(data, 0, 130);
			string partial = Hex(hash.GetCurrentHash());
			hash.AppendData(data.AsSpan(130));
			Console.WriteLine("incremental: " + (partial == Hex(SHA512.HashData(data.AsSpan(0, 130)))) + " " + (Hex(hash.GetHashAndReset()) == Hex(SHA512.HashData(data))) + " " + hash.HashLengthInBytes
				+ " " + hash.AlgorithmName.Name + " " + (Hex(hash.GetHashAndReset()) == Hex(SHA512.HashData(new byte[0]))));
		}

		using (IncrementalHash hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, Encoding.ASCII.GetBytes("key")))
		{
			hmac.AppendData(Encoding.ASCII.GetBytes("The quick brown fox "));
			string partial = Hex(hmac.GetCurrentHash());
			hmac.AppendData(Encoding.ASCII.GetBytes("jumps over the lazy dog"));
			Console.WriteLine("incremental hmac: " + partial.Substring(0, 16) + " " + Hex(hmac.GetHashAndReset()));
		}

		using (MD5 md5 = MD5.Create())
		using (var stream = new MemoryStream(Pattern(10000)))
		{
			stream.Position = 5000;
			Console.WriteLine("stream: " + Hex(md5.ComputeHash(stream)) + " " + stream.Position + " " + Hex(SHA1.HashData(new MemoryStream(Pattern(300)))).Substring(0, 16));
		}
	}

	private static byte[] Repeat(byte value, int count)
	{
		var bytes = new byte[count];
		for (int i = 0; i != count; ++i) bytes[i] = value;
		return bytes;
	}

	private static void Hmacs()
	{
		Console.WriteLine("-- hmac --");

		// the test cases of RFC 4231
		byte[][] keys = { Repeat(0x0b, 20), Encoding.ASCII.GetBytes("Jefe"), Repeat(0xaa, 20), Repeat(0xaa, 131), Repeat(0xaa, 131) };
		byte[][] messages =
		{
			Encoding.ASCII.GetBytes("Hi There"), Encoding.ASCII.GetBytes("what do ya want for nothing?"), Repeat(0xdd, 50),
			Encoding.ASCII.GetBytes("Test Using Larger Than Block-Size Key - Hash Key First"),
			Encoding.ASCII.GetBytes("This is a test using a larger than block-size key and a larger than block-size data. The key needs to be hashed before being used by the HMAC algorithm.")
		};
		for (int i = 0; i != keys.Length; ++i)
		{
			Console.WriteLine("case " + (i + 1));
			Console.WriteLine("  sha256 " + Hex(HMACSHA256.HashData(keys[i], messages[i])));
			Console.WriteLine("  sha384 " + Hex(HMACSHA384.HashData(keys[i], messages[i])));
			Console.WriteLine("  sha512 " + Hex(HMACSHA512.HashData(keys[i], messages[i])));
			Console.WriteLine("  sha1   " + Hex(HMACSHA1.HashData(keys[i], messages[i])) + " md5 " + Hex(HMACMD5.HashData(keys[i], messages[i])));
		}

		byte[] key = Encoding.ASCII.GetBytes("key");
		byte[] fox = Encoding.ASCII.GetBytes("The quick brown fox jumps over the lazy dog");
		using (var hmac = new HMACSHA256(key))
		{
			string first = Hex(hmac.ComputeHash(fox));
			string second = Hex(hmac.ComputeHash(fox));
			Console.WriteLine(first + " " + (first == second) + " " + hmac.HashSize + " " + hmac.HashName + " " + Encoding.ASCII.GetString(hmac.Key));

			hmac.TransformBlock(fox, 0, 10, null, 0);
			hmac.TransformFinalBlock(fox, 10, fox.Length - 10);
			Console.WriteLine("blocks: " + (Hex(hmac.Hash!) == first) + " " + (Hex(hmac.ComputeHash(new MemoryStream(fox))) == first));

			hmac.Key = Encoding.ASCII.GetBytes("another key");
			Console.WriteLine("other key: " + Hex(hmac.ComputeHash(fox)).Substring(0, 16) + " " + (Hex(hmac.ComputeHash(fox)) == Hex(HMACSHA256.HashData(Encoding.ASCII.GetBytes("another key"), fox))));
		}

		using (var random = new HMACSHA256())
		using (var random512 = new HMACSHA512())
		{
			Console.WriteLine("random keys: " + random.Key.Length + " " + random512.Key.Length + " " + (Hex(random.Key) != Hex(new HMACSHA256().Key)));
		}

		Span<byte> destination = stackalloc byte[64];
		Console.WriteLine("span: " + HMACSHA256.HashData(key, fox, destination) + " " + HMACSHA512.TryHashData(key, fox, destination, out int written) + " " + written
			+ " " + HMACSHA512.TryHashData(key, fox, destination.Slice(0, 63), out written) + " " + written
			+ " " + Hex(CryptographicOperations.HmacData(HashAlgorithmName.SHA1, key, fox)));

		byte[] a = HMACSHA256.HashData(key, fox);
		byte[] b = HMACSHA256.HashData(key, fox);
		byte[] c = (byte[])a.Clone();
		c[31] ^= 1;
		Console.WriteLine("fixed time: " + CryptographicOperations.FixedTimeEquals(a, b) + " " + CryptographicOperations.FixedTimeEquals(a, c) + " " + CryptographicOperations.FixedTimeEquals(a, a.AsSpan(0, 31))
			+ " " + CryptographicOperations.FixedTimeEquals(new byte[0], new byte[0]));
		CryptographicOperations.ZeroMemory(c);
		Console.WriteLine("zeroed: " + Hex(c).Substring(0, 8));
	}

	private static void Passwords()
	{
		Console.WriteLine("-- passwords --");
		byte[] salt = Encoding.ASCII.GetBytes("salt");
		Console.WriteLine(Hex(Rfc2898DeriveBytes.Pbkdf2("password", salt, 1, HashAlgorithmName.SHA1, 20)));
		Console.WriteLine(Hex(Rfc2898DeriveBytes.Pbkdf2("password", salt, 2, HashAlgorithmName.SHA256, 32)));
		Console.WriteLine(Hex(Rfc2898DeriveBytes.Pbkdf2("password", salt, 4096, HashAlgorithmName.SHA256, 40)));
		Console.WriteLine(Hex(Rfc2898DeriveBytes.Pbkdf2(Encoding.ASCII.GetBytes("passwordPASSWORDpassword"), Encoding.ASCII.GetBytes("saltSALTsaltSALTsaltSALTsaltSALTsalt"), 1000, HashAlgorithmName.SHA512, 70)));
	}

	private static void RandomNumbers()
	{
		Console.WriteLine("-- random numbers --");
		byte[] first = RandomNumberGenerator.GetBytes(32);
		byte[] second = RandomNumberGenerator.GetBytes(32);
		int zeros = 0;
		foreach (byte value in first) zeros += value == 0 ? 1 : 0;
		Console.WriteLine(first.Length + " " + (Hex(first) != Hex(second)) + " " + (zeros < 16) + " " + RandomNumberGenerator.GetBytes(0).Length);

		Span<byte> filled = stackalloc byte[64];
		RandomNumberGenerator.Fill(filled);
		int different = 0;
		for (int i = 1; i != filled.Length; ++i) different += filled[i] != filled[0] ? 1 : 0;
		Console.WriteLine("fill: " + (different > 32));

		bool inRange = true;
		var seen = new bool[6];
		for (int i = 0; i != 2000; ++i)
		{
			int value = RandomNumberGenerator.GetInt32(6);
			int ranged = RandomNumberGenerator.GetInt32(-5, 5);
			inRange &= value >= 0 && value < 6 && ranged >= -5 && ranged < 5;
			if (value >= 0 && value < 6) seen[value] = true;
		}
		Console.WriteLine("range: " + inRange + " " + (seen[0] && seen[1] && seen[2] && seen[3] && seen[4] && seen[5]) + " " + RandomNumberGenerator.GetInt32(7, 8) + " " + RandomNumberGenerator.GetInt32(1));

		using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
		{
			var data = new byte[20];
			generator.GetBytes(data);
			var nonZero = new byte[200];
			generator.GetNonZeroBytes(nonZero);
			Console.WriteLine("generator: " + (Hex(data) != Hex(new byte[20])) + " " + (Array.IndexOf(nonZero, (byte)0) < 0));
		}

		string hex = RandomNumberGenerator.GetHexString(15, true);
		string letters = RandomNumberGenerator.GetString("abc", 40);
		Console.WriteLine("text: " + hex.Length + " " + (hex == hex.ToLowerInvariant()) + " " + letters.Length + " " + (letters.Trim('a', 'b', 'c').Length == 0));

		try
		{
			RandomNumberGenerator.GetInt32(5, 5);
		}
		catch (ArgumentException)
		{
			Console.WriteLine("empty range: ArgumentException");
		}
	}

	private static string TryDecode(string text)
	{
		try
		{
			return Hex(Base64Url.DecodeFromChars(text));
		}
		catch (FormatException)
		{
			return "FormatException";
		}
	}

	private static void UrlBase64()
	{
		Console.WriteLine("-- base64url --");
		for (int length = 0; length != 8; ++length)
		{
			byte[] data = new byte[length];
			for (int i = 0; i != length; ++i) data[i] = (byte)(0xfb + i * 0x11);
			string text = Base64Url.EncodeToString(data);
			Console.WriteLine(length + ": " + text + " " + Convert.ToBase64String(data) + " " + (Hex(Base64Url.DecodeFromChars(text)) == Hex(data)) + " " + Base64Url.GetEncodedLength(length)
				+ " " + Base64Url.GetMaxDecodedLength(text.Length) + " " + Base64Url.IsValid(text));
		}

		Console.WriteLine(TryDecode("-_-_") + " " + TryDecode("+/+/") + " " + TryDecode("QQ") + " " + TryDecode("QQ==") + " " + TryDecode("QQ=") + " " + TryDecode("Q") + " " + TryDecode("QUI") + " " + TryDecode("QUI=")
			+ " " + TryDecode("QUJD") + " " + TryDecode("QUJD=") + " " + TryDecode("QU JD\r\n") + " " + TryDecode("QQ%%") + " " + TryDecode("Q=Q=") + " " + TryDecode("QR") + " " + TryDecode("") + " " + TryDecode("QUJDR")
			+ " " + TryDecode("QQ===") + " " + TryDecode("QUI==") + " " + TryDecode("QQ=%") + " " + TryDecode("QQ= =") + " " + TryDecode("=") + " " + TryDecode("Q Q") + " " + TryDecode("QUJDRA=="));

		Span<char> chars = stackalloc char[8];
		Span<byte> bytes = stackalloc byte[4];
		Console.WriteLine(Base64Url.EncodeToChars(new byte[] { 1, 2, 3, 4 }, chars) + " " + new string(chars.Slice(0, 6)) + " " + Base64Url.TryEncodeToChars(new byte[7], chars, out int written) + " " + written
			+ " " + Base64Url.DecodeFromChars("AQIDBA", bytes) + " " + bytes[3] + " " + Base64Url.TryDecodeFromChars("AQIDBAUG", bytes, out written) + " " + Base64Url.TryDecodeFromChars("AQID", bytes, out written) + " " + written
			+ " " + Encoding.ASCII.GetString(Base64Url.EncodeToUtf8(new byte[] { 0xff, 0xee })) + " " + Hex(Base64Url.DecodeFromUtf8(Encoding.ASCII.GetBytes("_-4"))) + " " + Base64Url.IsValid("a b", out int decoded) + " " + decoded
			+ " " + Base64Url.IsValid("a+b"));
	}

	// The example of RFC 7515, appendix A.1: a JSON Web Signature with HMAC SHA-256.
	private static void WebSignature()
	{
		Console.WriteLine("-- json web signature --");
		string header = "{\"typ\":\"JWT\",\r\n \"alg\":\"HS256\"}";
		string payload = "{\"iss\":\"joe\",\r\n \"exp\":1300819380,\r\n \"http://example.com/is_root\":true}";
		byte[] key = Base64Url.DecodeFromChars("AyM1SysPpbyDfgZld3umj1qzKObwVMkoqQ-EstJQLr_T-1qS0gZH75aKtMN3Yj0iPS4hcgUuTwjAzZr1Z9CAow");

		string signingInput = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(header)) + "." + Base64Url.EncodeToString(Encoding.UTF8.GetBytes(payload));
		string signature = Base64Url.EncodeToString(HMACSHA256.HashData(key, Encoding.ASCII.GetBytes(signingInput)));
		string token = signingInput + "." + signature;
		Console.WriteLine(key.Length + " " + token);

		// what the receiver does
		string[] parts = token.Split('.');
		byte[] expected = HMACSHA256.HashData(key, Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]));
		Console.WriteLine("valid: " + CryptographicOperations.FixedTimeEquals(expected, Base64Url.DecodeFromChars(parts[2])) + " " + Encoding.UTF8.GetString(Base64Url.DecodeFromChars(parts[1])).Replace("\r\n", ""));

		string forged = parts[0] + "." + Base64Url.EncodeToString(Encoding.UTF8.GetBytes(payload.Replace("joe", "eve"))) + "." + parts[2];
		parts = forged.Split('.');
		expected = HMACSHA256.HashData(key, Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]));
		Console.WriteLine("forged: " + CryptographicOperations.FixedTimeEquals(expected, Base64Url.DecodeFromChars(parts[2])));
	}
}
