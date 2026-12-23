using System;
using System.Runtime.Intrinsics;
using ArmAes = System.Runtime.Intrinsics.Arm.Aes;
using ArmCrc32 = System.Runtime.Intrinsics.Arm.Crc32;
using ArmDp = System.Runtime.Intrinsics.Arm.Dp;
using ArmSha1 = System.Runtime.Intrinsics.Arm.Sha1;
using ArmSha256 = System.Runtime.Intrinsics.Arm.Sha256;
using AvxVnni = System.Runtime.Intrinsics.X86.AvxVnni;
using Pclmulqdq = System.Runtime.Intrinsics.X86.Pclmulqdq;
using X86Aes = System.Runtime.Intrinsics.X86.Aes;

// The instruction sets that are in no SIMD level and are named one by one (--simd-extension): cryptography,
// checksums and dot products. As in Program.cs every result is computed by plain code, which is printed, and by
// the intrinsic when the build has its extension, and the two must agree. Where a result is known from a
// standard (the cipher text of FIPS 197, the digests of "abc"), the plain code is checked against it first.
internal static unsafe partial class Program
{
	// ---- AES, as plain code ----

	private static readonly byte[] sbox = new byte[256];
	private static readonly byte[] inverseSbox = new byte[256];

	private static byte Times2(byte value) => (byte)((value << 1) ^ ((value & 0x80) != 0 ? 0x1B : 0));

	/// <summary>The product of two numbers as polynomials modulo the one of AES.</summary>
	private static byte Times(byte value, int factor)
	{
		byte result = 0;
		for (; factor != 0; factor >>= 1)
		{
			if ((factor & 1) != 0) result ^= value;
			value = Times2(value);
		}
		return result;
	}

	private static byte RotateLeft8(byte value, int count) => (byte)((value << count) | (value >> (8 - count)));

	/// <summary>The substitution table: the inverse of each number, then the same change of its bits for all.</summary>
	private static void MakeSbox()
	{
		byte p = 1, q = 1;
		do
		{
			p = (byte)(p ^ Times2(p));
			q ^= (byte)(q << 1);
			q ^= (byte)(q << 2);
			q ^= (byte)(q << 4);
			if ((q & 0x80) != 0) q ^= 0x09;
			sbox[p] = (byte)(q ^ RotateLeft8(q, 1) ^ RotateLeft8(q, 2) ^ RotateLeft8(q, 3) ^ RotateLeft8(q, 4) ^ 0x63);
		}
		while (p != 1);
		sbox[0] = 0x63;
		for (int i = 0; i < 256; i++) inverseSbox[sbox[i]] = (byte)i;
	}

	private static byte[] Xor(byte[] left, byte[] right) => Each(16, i => (byte)(left[i] ^ right[i]));
	private static byte[] SubBytes(byte[] state) => Each(16, i => sbox[state[i]]);
	private static byte[] InverseSubBytes(byte[] state) => Each(16, i => inverseSbox[state[i]]);

	// byte i of the state is row i % 4 of column i / 4
	private static byte[] ShiftRows(byte[] state) => Each(16, i => state[4 * ((i / 4 + i % 4) % 4) + i % 4]);
	private static byte[] InverseShiftRows(byte[] state) => Each(16, i => state[4 * ((i / 4 - i % 4 + 4) % 4) + i % 4]);

	private static byte[] MixColumns(byte[] state, int f0, int f1, int f2, int f3)
	{
		int[] factors = { f0, f1, f2, f3 };
		return Each(16, i =>
		{
			int column = i / 4 * 4, row = i % 4;
			byte result = 0;
			for (int k = 0; k < 4; k++) result ^= Times(state[column + (row + k) % 4], factors[k]);
			return result;
		});
	}

	private static byte[] MixColumns(byte[] state) => MixColumns(state, 2, 3, 1, 1);
	private static byte[] InverseMixColumns(byte[] state) => MixColumns(state, 14, 11, 13, 9);

	/// <summary>The eleven round keys of AES-128.</summary>
	private static byte[][] ExpandKey(byte[] key)
	{
		byte[] words = new byte[176];
		Array.Copy(key, words, 16);
		byte constant = 1;
		for (int i = 16; i < 176; i += 4)
		{
			byte t0 = words[i - 4], t1 = words[i - 3], t2 = words[i - 2], t3 = words[i - 1];
			if (i % 16 == 0)
			{
				byte first = t0;
				t0 = (byte)(sbox[t1] ^ constant);
				t1 = sbox[t2];
				t2 = sbox[t3];
				t3 = sbox[first];
				constant = Times2(constant);
			}
			words[i] = (byte)(words[i - 16] ^ t0);
			words[i + 1] = (byte)(words[i - 15] ^ t1);
			words[i + 2] = (byte)(words[i - 14] ^ t2);
			words[i + 3] = (byte)(words[i - 13] ^ t3);
		}
		return Each(11, round => Each(16, i => words[16 * round + i]));
	}

	private static byte[] Encrypt(byte[] block, byte[][] keys)
	{
		byte[] state = Xor(block, keys[0]);
		for (int round = 1; round < 10; round++) state = Xor(MixColumns(ShiftRows(SubBytes(state))), keys[round]);
		return Xor(ShiftRows(SubBytes(state)), keys[10]);
	}

	// ---- polynomials, checksums ----

	/// <summary>The product of two polynomials of 64 bits: the lower and the upper half of its 127 bits.</summary>
	private static ulong[] PolynomialMultiply(ulong left, ulong right)
	{
		ulong low = 0, high = 0;
		for (int i = 0; i < 64; i++)
		{
			if (((right >> i) & 1) == 0) continue;
			low ^= left << i;
			if (i != 0) high ^= left >> (64 - i);
		}
		return new[] { low, high };
	}

	/// <summary>A CRC of 32 bits, bit by bit, lowest bit first: 0xEDB88320 is the polynomial of zlib, 0x82F63B78 the one of Castagnoli.</summary>
	private static uint Crc(uint polynomial, uint crc, ulong data, int bits)
	{
		for (int i = 0; i < bits; i++)
		{
			uint bit = (crc ^ (uint)(data >> i)) & 1;
			crc >>= 1;
			if (bit != 0) crc ^= polynomial;
		}
		return crc;
	}

	// ---- SHA-1 and SHA-256, as plain code ----

	private static uint RotateLeft(uint value, int count) => (value << count) | (value >> (32 - count));
	private static uint RotateRight(uint value, int count) => (value >> count) | (value << (32 - count));

	private static readonly uint[] sha1Start = { 0x67452301, 0xEFCDAB89, 0x98BADCFE, 0x10325476, 0xC3D2E1F0 };
	private static readonly uint[] sha1Constants = { 0x5A827999, 0x6ED9EBA1, 0x8F1BBCDC, 0xCA62C1D6 };

	private static uint[] Sha1Block(uint[] start, uint[] message)
	{
		uint[] w = new uint[80];
		Array.Copy(message, w, 16);
		for (int t = 16; t < 80; t++) w[t] = RotateLeft(w[t - 3] ^ w[t - 8] ^ w[t - 14] ^ w[t - 16], 1);

		uint a = start[0], b = start[1], c = start[2], d = start[3], e = start[4];
		for (int t = 0; t < 80; t++)
		{
			uint f = t < 20 ? (b & c) | (~b & d) : t < 40 || t >= 60 ? b ^ c ^ d : (b & c) | (b & d) | (c & d);
			uint next = RotateLeft(a, 5) + f + e + sha1Constants[t / 20] + w[t];
			e = d;
			d = c;
			c = RotateLeft(b, 30);
			b = a;
			a = next;
		}
		return new[] { start[0] + a, start[1] + b, start[2] + c, start[3] + d, start[4] + e };
	}

	private static readonly uint[] sha256Start = { 0x6A09E667, 0xBB67AE85, 0x3C6EF372, 0xA54FF53A, 0x510E527F, 0x9B05688C, 0x1F83D9AB, 0x5BE0CD19 };
	private static readonly uint[] sha256Constants =
	{
		0x428A2F98, 0x71374491, 0xB5C0FBCF, 0xE9B5DBA5, 0x3956C25B, 0x59F111F1, 0x923F82A4, 0xAB1C5ED5,
		0xD807AA98, 0x12835B01, 0x243185BE, 0x550C7DC3, 0x72BE5D74, 0x80DEB1FE, 0x9BDC06A7, 0xC19BF174,
		0xE49B69C1, 0xEFBE4786, 0x0FC19DC6, 0x240CA1CC, 0x2DE92C6F, 0x4A7484AA, 0x5CB0A9DC, 0x76F988DA,
		0x983E5152, 0xA831C66D, 0xB00327C8, 0xBF597FC7, 0xC6E00BF3, 0xD5A79147, 0x06CA6351, 0x14292967,
		0x27B70A85, 0x2E1B2138, 0x4D2C6DFC, 0x53380D13, 0x650A7354, 0x766A0ABB, 0x81C2C92E, 0x92722C85,
		0xA2BFE8A1, 0xA81A664B, 0xC24B8B70, 0xC76C51A3, 0xD192E819, 0xD6990624, 0xF40E3585, 0x106AA070,
		0x19A4C116, 0x1E376C08, 0x2748774C, 0x34B0BCB5, 0x391C0CB3, 0x4ED8AA4A, 0x5B9CCA4F, 0x682E6FF3,
		0x748F82EE, 0x78A5636F, 0x84C87814, 0x8CC70208, 0x90BEFFFA, 0xA4506CEB, 0xBEF9A3F7, 0xC67178F2
	};

	private static uint[] Sha256Block(uint[] start, uint[] message)
	{
		uint[] w = new uint[64];
		Array.Copy(message, w, 16);
		for (int t = 16; t < 64; t++)
		{
			uint s0 = RotateRight(w[t - 15], 7) ^ RotateRight(w[t - 15], 18) ^ (w[t - 15] >> 3);
			uint s1 = RotateRight(w[t - 2], 17) ^ RotateRight(w[t - 2], 19) ^ (w[t - 2] >> 10);
			w[t] = w[t - 16] + s0 + w[t - 7] + s1;
		}

		uint[] h = (uint[])start.Clone();
		for (int t = 0; t < 64; t++)
		{
			uint s1 = RotateRight(h[4], 6) ^ RotateRight(h[4], 11) ^ RotateRight(h[4], 25);
			uint choose = (h[4] & h[5]) ^ (~h[4] & h[6]);
			uint t1 = h[7] + s1 + choose + sha256Constants[t] + w[t];
			uint s0 = RotateRight(h[0], 2) ^ RotateRight(h[0], 13) ^ RotateRight(h[0], 22);
			uint majority = (h[0] & h[1]) ^ (h[0] & h[2]) ^ (h[1] & h[2]);
			for (int i = 7; i > 0; i--) h[i] = h[i - 1];
			h[4] += t1;
			h[0] = t1 + s0 + majority;
		}
		return Each(8, i => start[i] + h[i]);
	}

	/// <summary>The one block of the message "abc": its three bytes, the bit that ends it, and its length in bits.</summary>
	private static uint[] MessageAbc() => Each(16, i => i == 0 ? 0x61626380u : i == 15 ? 24u : 0u);

	private static Vector128<uint> Words(uint[] values, int index) => Vector128.Create(values[index], values[index + 1], values[index + 2], values[index + 3]);

	private static bool Same<T>(T[] left, T[] right) where T : IEquatable<T>
	{
		if (left.Length != right.Length) return false;
		for (int i = 0; i < left.Length; i++)
		{
			if (!left[i].Equals(right[i])) return false;
		}
		return true;
	}

	private static void CheckArray<T>(string name, T[] expected, T[] actual) where T : IEquatable<T>
	{
		if (!Same(expected, actual)) Fail(name);
	}

	// ---- the tests ----

	private static void TestCryptography()
	{
		Console.WriteLine("---- AES and polynomials ----");
		MakeSbox();
		byte[] block = Each(16, i => (byte)(i * 0x11));
		byte[] key = Each(16, i => (byte)i);
		byte[] a = Each(16, i => ba[i]);
		byte[] b = Each(16, i => bb[i]);
		byte[][] keys = ExpandKey(key);

		// FIPS 197, appendix C.1
		byte[] cipher = Expect("cipher text", Encrypt(block, keys));
		CheckArray("the cipher text of FIPS 197", new byte[] { 0x69, 0xC4, 0xE0, 0xD8, 0x6A, 0x7B, 0x04, 0x30, 0xD8, 0xCD, 0xB7, 0x80, 0x70, 0xB4, 0xC5, 0x5A }, cipher);
		byte[] lastKey = Expect("last round key", keys[10]);

		// the rounds as ARM has them: the key is added first, and mixing the columns is an instruction of its own
		byte[] addSubstituteShift = Expect("add, substitute, shift", ShiftRows(SubBytes(Xor(a, b))));
		byte[] addShiftSubstituteBack = Expect("add, shift back, substitute back", InverseSubBytes(InverseShiftRows(Xor(a, b))));
		byte[] mixed = Expect("mix columns", MixColumns(a));
		byte[] mixedBack = Expect("mix columns back", InverseMixColumns(a));

		ulong p = 0x8000000000000001, q = 0xFEDCBA9876543210, r = 0x0123456789ABCDEF, s = 0xFFFFFFFFFFFFFFFF;
		ulong[] product = Expect("polynomial product", PolynomialMultiply(q, r));
		ulong[] productOfOnes = Expect("polynomial product of ones", PolynomialMultiply(s, s));
		ulong[] productOfEnds = Expect("polynomial product of ends", PolynomialMultiply(p, q));

		if (ArmAes.IsSupported)
		{
			Vector128<byte> va = Vector128.Create(a), vb = Vector128.Create(b);
			Check("Arm.Aes.Encrypt", addSubstituteShift, ArmAes.Encrypt(va, vb));
			Check("Arm.Aes.Decrypt", addShiftSubstituteBack, ArmAes.Decrypt(va, vb));
			Check("Arm.Aes.MixColumns", mixed, ArmAes.MixColumns(va));
			Check("Arm.Aes.InverseMixColumns", mixedBack, ArmAes.InverseMixColumns(va));

			// a whole block, there and back
			Vector128<byte> state = Vector128.Create(block);
			for (int round = 0; round < 9; round++) state = ArmAes.MixColumns(ArmAes.Encrypt(state, Vector128.Create(keys[round])));
			state = Vector128.Xor(ArmAes.Encrypt(state, Vector128.Create(keys[9])), Vector128.Create(keys[10]));
			Check("Arm.Aes, a block", cipher, state);

			state = ArmAes.Decrypt(state, Vector128.Create(keys[10]));
			for (int round = 9; round > 0; round--)
			{
				state = ArmAes.Decrypt(ArmAes.InverseMixColumns(Vector128.Xor(state, Vector128.Create(keys[round]))), Vector128<byte>.Zero);
			}
			Check("Arm.Aes, a block back", block, Vector128.Xor(state, Vector128.Create(keys[0])));
			Check("Arm.Aes, last round key", lastKey, Vector128.Create(keys[10]));

			Check("Arm.Aes.PolynomialMultiplyWideningLower", product, ArmAes.PolynomialMultiplyWideningLower(Vector64.CreateScalar(q), Vector64.CreateScalar(r)));
			Check("Arm.Aes.PolynomialMultiplyWideningLower, ones", productOfOnes, ArmAes.PolynomialMultiplyWideningLower(Vector64.CreateScalar(s), Vector64.CreateScalar(s)));
			Check("Arm.Aes.PolynomialMultiplyWideningLower, long", Each(2, i => (long)productOfEnds[i]),
				ArmAes.PolynomialMultiplyWideningLower(Vector64.CreateScalar((long)p), Vector64.CreateScalar((long)q)));
			Check("Arm.Aes.PolynomialMultiplyWideningUpper", product, ArmAes.PolynomialMultiplyWideningUpper(Vector128.Create(s, q), Vector128.Create(p, r)));
			Check("Arm.Aes.PolynomialMultiplyWideningUpper, long", Each(2, i => (long)productOfEnds[i]),
				ArmAes.PolynomialMultiplyWideningUpper(Vector128.Create(1L, (long)p), Vector128.Create(2L, (long)q)));
		}

		// the rounds as x86 has them: a whole round is one instruction, and the key is added last
		byte[] wholeRound = Expect("substitute, shift, mix, add", Xor(MixColumns(ShiftRows(SubBytes(a))), b));
		byte[] lastRound = Expect("substitute, shift, add", Xor(ShiftRows(SubBytes(a)), b));
		byte[] roundBack = Expect("shift back, substitute back, mix back, add", Xor(InverseMixColumns(InverseSubBytes(InverseShiftRows(a))), b));
		byte[] lastRoundBack = Expect("shift back, substitute back, add", Xor(InverseSubBytes(InverseShiftRows(a)), b));

		// what the key expansion needs of a round key: its second and fourth word substituted, and each of
		// them rotated with the round constant added
		const byte constant = 0x1B;
		byte[] assist = Expect("key generation", Each(16, i => (byte)(i % 8 < 4 ? sbox[a[i + 4]] : sbox[a[i / 4 * 4 + (i + 1) % 4]] ^ (i % 4 == 0 ? constant : 0))));

		if (X86Aes.IsSupported)
		{
			Vector128<byte> va = Vector128.Create(a), vb = Vector128.Create(b);
			Check("X86.Aes.Encrypt", wholeRound, X86Aes.Encrypt(va, vb));
			Check("X86.Aes.EncryptLast", lastRound, X86Aes.EncryptLast(va, vb));
			Check("X86.Aes.Decrypt", roundBack, X86Aes.Decrypt(va, vb));
			Check("X86.Aes.DecryptLast", lastRoundBack, X86Aes.DecryptLast(va, vb));
			Check("X86.Aes.InverseMixColumns", mixedBack, X86Aes.InverseMixColumns(va));
			Check("X86.Aes.KeygenAssist", assist, X86Aes.KeygenAssist(va, constant));

			// the second round key out of the first, as a program makes it
			Vector128<uint> first = Vector128.Create(key).AsUInt32();
			uint word = X86Aes.KeygenAssist(first.AsByte(), 1).AsUInt32().GetElement(3);
			uint[] second = new uint[4];
			for (int i = 0; i < 4; i++) second[i] = word ^= first.GetElement(i);
			Check("X86.Aes, second round key", keys[1], Vector128.Create(second).AsByte());

			// a whole block, there and back: the way back takes the round keys with their columns mixed back
			Vector128<byte> state = Vector128.Xor(Vector128.Create(block), Vector128.Create(keys[0]));
			for (int i = 1; i < 10; i++) state = X86Aes.Encrypt(state, Vector128.Create(keys[i]));
			state = X86Aes.EncryptLast(state, Vector128.Create(keys[10]));
			Check("X86.Aes, a block", cipher, state);

			state = Vector128.Xor(state, Vector128.Create(keys[10]));
			for (int i = 9; i > 0; i--) state = X86Aes.Decrypt(state, X86Aes.InverseMixColumns(Vector128.Create(keys[i])));
			state = X86Aes.DecryptLast(state, Vector128.Create(keys[0]));
			Check("X86.Aes, a block back", block, state);
		}

		if (Pclmulqdq.IsSupported)
		{
			// bit 0 of the constant picks the half of the left vector, bit 4 the half of the right one
			Check("X86.Pclmulqdq.CarrylessMultiply, lower halves", product, Pclmulqdq.CarrylessMultiply(Vector128.Create(q, s), Vector128.Create(r, p), 0x00));
			Check("X86.Pclmulqdq.CarrylessMultiply, upper halves", product, Pclmulqdq.CarrylessMultiply(Vector128.Create(s, q), Vector128.Create(p, r), 0x11));
			Check("X86.Pclmulqdq.CarrylessMultiply, upper and lower", productOfOnes, Pclmulqdq.CarrylessMultiply(Vector128.Create(p, s), Vector128.Create(s, q), 0x01));
			Check("X86.Pclmulqdq.CarrylessMultiply, lower and upper, long", Each(2, i => (long)productOfEnds[i]),
				Pclmulqdq.CarrylessMultiply(Vector128.Create((long)p, 1L), Vector128.Create(2L, (long)q), 0x10));
		}
	}

	private static void TestChecksums()
	{
		Console.WriteLine("---- CRC32 ----");
		const uint zlib = 0xEDB88320, castagnoli = 0x82F63B78;

		// the check value of each polynomial: the CRC of the digits 1 to 9
		uint digits = 0xFFFFFFFF, digitsC = 0xFFFFFFFF;
		for (int i = 0; i < 9; i++)
		{
			digits = Crc(zlib, digits, (ulong)('1' + i), 8);
			digitsC = Crc(castagnoli, digitsC, (ulong)('1' + i), 8);
		}
		Check("the check value of CRC-32", 0xCBF43926, Expect("digits", ~digits));
		Check("the check value of CRC-32C", 0xE3069283, Expect("digits, Castagnoli", ~digitsC));

		uint[] seeds = { 0, 0xFFFFFFFF, 0x12345678, 0x80000001 };
		ulong[] data = { 0, 0xFFFFFFFFFFFFFFFF, 0x3837363534333231, 0x8000000000000001 };
		for (int i = 0; i < seeds.Length; i++)
		{
			uint seed = seeds[i];
			ulong value = data[i];
			long bytes = Expect("bytes", Crc(zlib, seed, value, 8));
			long shorts = Expect("shorts", Crc(zlib, seed, value, 16));
			long ints = Expect("ints", Crc(zlib, seed, value, 32));
			long longs = Expect("longs", Crc(zlib, seed, value, 64));
			long bytesC = Expect("bytes, Castagnoli", Crc(castagnoli, seed, value, 8));
			long shortsC = Expect("shorts, Castagnoli", Crc(castagnoli, seed, value, 16));
			long intsC = Expect("ints, Castagnoli", Crc(castagnoli, seed, value, 32));
			long longsC = Expect("longs, Castagnoli", Crc(castagnoli, seed, value, 64));

			if (ArmCrc32.IsSupported)
			{
				Check("Arm.Crc32.ComputeCrc32, byte", bytes, ArmCrc32.ComputeCrc32(seed, (byte)value));
				Check("Arm.Crc32.ComputeCrc32, ushort", shorts, ArmCrc32.ComputeCrc32(seed, (ushort)value));
				Check("Arm.Crc32.ComputeCrc32, uint", ints, ArmCrc32.ComputeCrc32(seed, (uint)value));
				Check("Arm.Crc32.ComputeCrc32C, byte", bytesC, ArmCrc32.ComputeCrc32C(seed, (byte)value));
				Check("Arm.Crc32.ComputeCrc32C, ushort", shortsC, ArmCrc32.ComputeCrc32C(seed, (ushort)value));
				Check("Arm.Crc32.ComputeCrc32C, uint", intsC, ArmCrc32.ComputeCrc32C(seed, (uint)value));

				// the form on a number of the size of a pointer takes eight bytes in a 64 bit process and four otherwise
				bool wideNumbers = IntPtr.Size == 8;
				nuint number = wideNumbers ? (nuint)value : (uint)value;
				Check("Arm.Crc32.ComputeCrc32, nuint", wideNumbers ? longs : ints, ArmCrc32.ComputeCrc32(seed, number));
				Check("Arm.Crc32.ComputeCrc32C, nuint", wideNumbers ? longsC : intsC, ArmCrc32.ComputeCrc32C(seed, number));
			}
			if (ArmCrc32.Arm64.IsSupported)
			{
				Check("Arm.Crc32.Arm64.ComputeCrc32", longs, ArmCrc32.Arm64.ComputeCrc32(seed, value));
				Check("Arm.Crc32.Arm64.ComputeCrc32C", longsC, ArmCrc32.Arm64.ComputeCrc32C(seed, value));
			}
		}
	}

	private static void TestHashes()
	{
		Console.WriteLine("---- SHA-1 and SHA-256 ----");
		uint[] message = MessageAbc();
		uint[] other = Each(16, i => (uint)(i * 0x9E3779B9u + 0x7F4A7C15u));

		uint[] sha1 = Expect("SHA-1 of abc", Sha1Block(sha1Start, message));
		CheckArray("the SHA-1 of abc", new uint[] { 0xA9993E36, 0x4706816A, 0xBA3E2571, 0x7850C26C, 0x9CD0D89D }, sha1);
		uint[] sha1Other = Expect("SHA-1 of a second block", Sha1Block(sha1, other));

		uint[] sha256 = Expect("SHA-256 of abc", Sha256Block(sha256Start, message));
		CheckArray("the SHA-256 of abc", new uint[] { 0xBA7816BF, 0x8F01CFEA, 0x414140DE, 0x5DAE2223, 0xB00361A3, 0x96177A9C, 0xB410FF61, 0xF20015AD }, sha256);
		uint[] sha256Other = Expect("SHA-256 of a second block", Sha256Block(sha256, other));

		if (ArmSha1.IsSupported)
		{
			CheckArray("Arm.Sha1, abc", sha1, ArmSha1Block(sha1Start, message));
			CheckArray("Arm.Sha1, a second block", sha1Other, ArmSha1Block(sha1, other));
		}
		if (ArmSha256.IsSupported)
		{
			CheckArray("Arm.Sha256, abc", sha256, ArmSha256Block(sha256Start, message));
			CheckArray("Arm.Sha256, a second block", sha256Other, ArmSha256Block(sha256, other));
		}
	}

	/// <summary>One block of SHA-1 with the instructions of ARM: four rounds at a time, twenty times.</summary>
	private static uint[] ArmSha1Block(uint[] start, uint[] message)
	{
		Vector128<uint>[] w = new Vector128<uint>[20];
		Vector128<uint> abcd = Words(start, 0);
		uint e = start[4];
		for (int i = 0; i < 20; i++)
		{
			w[i] = i < 4 ? Words(message, 4 * i) : ArmSha1.ScheduleUpdate1(ArmSha1.ScheduleUpdate0(w[i - 4], w[i - 3], w[i - 2]), w[i - 1]);
			Vector128<uint> wk = Vector128.Add(w[i], Vector128.Create(sha1Constants[i / 5]));
			uint next = ArmSha1.FixedRotate(Vector64.CreateScalar(abcd.ToScalar())).ToScalar();
			Vector64<uint> last = Vector64.CreateScalar(e);
			abcd = i < 5 ? ArmSha1.HashUpdateChoose(abcd, last, wk) : i >= 10 && i < 15 ? ArmSha1.HashUpdateMajority(abcd, last, wk) : ArmSha1.HashUpdateParity(abcd, last, wk);
			e = next;
		}
		return Each(5, i => start[i] + (i < 4 ? abcd.GetElement(i) : e));
	}

	/// <summary>One block of SHA-256 with the instructions of ARM: four rounds at a time, sixteen times.</summary>
	private static uint[] ArmSha256Block(uint[] start, uint[] message)
	{
		Vector128<uint>[] w = new Vector128<uint>[16];
		Vector128<uint> abcd = Words(start, 0), efgh = Words(start, 4);
		for (int i = 0; i < 16; i++)
		{
			w[i] = i < 4 ? Words(message, 4 * i) : ArmSha256.ScheduleUpdate1(ArmSha256.ScheduleUpdate0(w[i - 4], w[i - 3]), w[i - 2], w[i - 1]);
			Vector128<uint> wk = Vector128.Add(w[i], Words(sha256Constants, 4 * i));
			Vector128<uint> before = abcd;
			abcd = ArmSha256.HashUpdate1(abcd, efgh, wk);
			efgh = ArmSha256.HashUpdate2(efgh, before, wk);
		}
		return Each(8, i => start[i] + (i < 4 ? abcd.GetElement(i) : efgh.GetElement(i - 4)));
	}

	private static void TestDotProducts()
	{
		Console.WriteLine("---- dot products of bytes ----");
		int[] addend = { 1, -1000, int.MaxValue, 0 };
		sbyte[] left = Each(16, i => (sbyte)ba[i]);
		sbyte[] right = Each(16, i => (sbyte)bb[i]);
		byte[] leftBytes = Each(16, i => ba[i]);
		byte[] rightBytes = Each(16, i => bb[i]);
		uint[] addendBytes = { 1, 4294967295, 2147483648, 0 };

		int[] signed = Expect("signed", Each(4, i => addend[i] + left[4 * i] * right[4 * i] + left[4 * i + 1] * right[4 * i + 1] + left[4 * i + 2] * right[4 * i + 2] + left[4 * i + 3] * right[4 * i + 3]));
		uint[] unsigned = Expect("unsigned", Each(4, i => (uint)(addendBytes[i] + leftBytes[4 * i] * rightBytes[4 * i] + leftBytes[4 * i + 1] * rightBytes[4 * i + 1]
			+ leftBytes[4 * i + 2] * rightBytes[4 * i + 2] + leftBytes[4 * i + 3] * rightBytes[4 * i + 3])));
		int[] signedThird = Expect("signed, with the third four", Each(4, i => addend[i] + left[4 * i] * right[8] + left[4 * i + 1] * right[9] + left[4 * i + 2] * right[10] + left[4 * i + 3] * right[11]));
		uint[] unsignedFirst = Expect("unsigned, with the first four", Each(4, i => (uint)(addendBytes[i] + leftBytes[4 * i] * rightBytes[0] + leftBytes[4 * i + 1] * rightBytes[1]
			+ leftBytes[4 * i + 2] * rightBytes[2] + leftBytes[4 * i + 3] * rightBytes[3])));

		if (ArmDp.IsSupported)
		{
			Check("Arm.Dp.DotProduct, signed", signed, ArmDp.DotProduct(Vector128.Create(addend), Vector128.Create(left), Vector128.Create(right)));
			Check("Arm.Dp.DotProduct, unsigned", unsigned, ArmDp.DotProduct(Vector128.Create(addendBytes), Vector128.Create(leftBytes), Vector128.Create(rightBytes)));
			Check("Arm.Dp.DotProductBySelectedQuadruplet, signed", signedThird,
				ArmDp.DotProductBySelectedQuadruplet(Vector128.Create(addend), Vector128.Create(left), Vector128.Create(right), 2));
			Check("Arm.Dp.DotProductBySelectedQuadruplet, unsigned", unsignedFirst,
				ArmDp.DotProductBySelectedQuadruplet(Vector128.Create(addendBytes), Vector128.Create(leftBytes), Vector128.Create(rightBytes), 0));
		}
	}

	private static int Saturate(long value) => value > int.MaxValue ? int.MaxValue : value < int.MinValue ? int.MinValue : (int)value;

	/// <summary>AVX-VNNI: bytes times signed bytes, or 16 bit numbers, added up into 32 bit numbers that wrap around or stop at their ends.</summary>
	private static void TestProductSums()
	{
		Console.WriteLine("---- sums of products ----");
		sbyte[] signed = Each(32, i => (sbyte)bb[i]);
		int[] ends = Each(8, i => i % 2 == 0 ? int.MaxValue - 1000 : int.MinValue + 1000);
		long Bytes(int i) => (long)ba[4 * i] * signed[4 * i] + ba[4 * i + 1] * signed[4 * i + 1] + ba[4 * i + 2] * signed[4 * i + 2] + ba[4 * i + 3] * signed[4 * i + 3];
		long Shorts(int i) => (long)sa[2 * i] * sb[2 * i] + (long)sa[2 * i + 1] * sb[2 * i + 1];

		int[] bytes = Expect("bytes", Each(8, i => (int)(ia[i] + Bytes(i))));
		int[] bytesAtEnds = Expect("bytes, at the ends", Each(8, i => (int)(ends[i] + Bytes(i))));
		int[] bytesStopped = Expect("bytes, stopped at the ends", Each(8, i => Saturate(ends[i] + Bytes(i))));
		int[] shorts = Expect("16 bit numbers", Each(8, i => (int)(ia[i] + Shorts(i))));
		int[] shortsAtEnds = Expect("16 bit numbers, at the ends", Each(8, i => (int)(ends[i] + Shorts(i))));
		int[] shortsStopped = Expect("16 bit numbers, stopped at the ends", Each(8, i => Saturate(ends[i] + Shorts(i))));

		if (AvxVnni.IsSupported)
		{
			Vector256<int> addend = Vector256.Create(ia), atEnds = Vector256.Create(ends);
			Vector256<byte> left = Vector256.Create(ba);
			Vector256<sbyte> right = Vector256.Create(signed);
			Vector256<short> leftShorts = Vector256.Create(sa), rightShorts = Vector256.Create(sb);
			Check("AvxVnni.MultiplyWideningAndAdd, bytes", bytes, AvxVnni.MultiplyWideningAndAdd(addend, left, right));
			Check("AvxVnni.MultiplyWideningAndAdd, bytes, at the ends", bytesAtEnds, AvxVnni.MultiplyWideningAndAdd(atEnds, left, right));
			Check("AvxVnni.MultiplyWideningAndAddSaturate, bytes", bytesStopped, AvxVnni.MultiplyWideningAndAddSaturate(atEnds, left, right));
			Check("AvxVnni.MultiplyWideningAndAdd, 16 bit", shorts, AvxVnni.MultiplyWideningAndAdd(addend, leftShorts, rightShorts));
			Check("AvxVnni.MultiplyWideningAndAdd, 16 bit, at the ends", shortsAtEnds, AvxVnni.MultiplyWideningAndAdd(atEnds, leftShorts, rightShorts));
			Check("AvxVnni.MultiplyWideningAndAddSaturate, 16 bit", shortsStopped, AvxVnni.MultiplyWideningAndAddSaturate(atEnds, leftShorts, rightShorts));

			// the 128 bit forms: the lower half of each
			Check("AvxVnni.MultiplyWideningAndAdd, bytes, 128", Each(4, i => bytes[i]), AvxVnni.MultiplyWideningAndAdd(addend.GetLower(), left.GetLower(), right.GetLower()));
			Check("AvxVnni.MultiplyWideningAndAddSaturate, bytes, 128", Each(4, i => bytesStopped[i]), AvxVnni.MultiplyWideningAndAddSaturate(atEnds.GetLower(), left.GetLower(), right.GetLower()));
			Check("AvxVnni.MultiplyWideningAndAdd, 16 bit, 128", Each(4, i => shorts[i]), AvxVnni.MultiplyWideningAndAdd(addend.GetLower(), leftShorts.GetLower(), rightShorts.GetLower()));
			Check("AvxVnni.MultiplyWideningAndAddSaturate, 16 bit, 128", Each(4, i => shortsStopped[i]),
				AvxVnni.MultiplyWideningAndAddSaturate(atEnds.GetLower(), leftShorts.GetLower(), rightShorts.GetLower()));
		}
	}

	private static void TestExtensions()
	{
		TestCryptography();
		TestChecksums();
		TestHashes();
		TestDotProducts();
		TestProductSums();
		TestNewerExtensions();
	}
}
