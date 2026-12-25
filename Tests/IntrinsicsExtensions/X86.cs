using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using System.Runtime.Intrinsics.Extensions.X86;

// The classes of System.Runtime.Intrinsics.Extensions.X86: F16c, Sha, Vaes, Avx512Ifma, AvxIfma, Avx512Bitalg,
// Avx512Vpopcntdq, Avx512Vp2intersect, Avx512Bf16, Sha512, Sm3, Sm4 and AvxNeConvert. The classes Sha512, Sm3
// and Sm4 of this file are the ones of x86: the ARM classes of those names are in another namespace, which
// this file does not name.
internal static partial class Program
{
	// ---- helpers ----

	private static T[] Elements<T>(Vector128<T> vector) => Each(Vector128<T>.Count, i => vector.GetElement(i));
	private static T[] Elements<T>(Vector256<T> vector) => Each(Vector256<T>.Count, i => vector.GetElement(i));
	private static T[] Elements<T>(Vector512<T> vector) => Each(Vector512<T>.Count, i => vector.GetElement(i));

	private static void Agree<T>(string name, T[] expected, T[] actual)
	{
		bool same = expected.Length == actual.Length;
		for (int i = 0; same && i < expected.Length; i++) same = EqualityComparer<T>.Default.Equals(expected[i], actual[i]);
		if (same) return;
		string text = name;
		for (int i = 0; i < actual.Length; i++) text += " " + actual[i]!.ToString();
		Fail(text);
	}

	private static void Agree(string name, float[] expected, float[] actual) => Agree(name, Each(expected.Length, i => Bits(expected[i])), Each(actual.Length, i => Bits(actual[i])));

	/// <summary>The first elements of an array, and zeros behind them.</summary>
	private static T[] Low<T>(T[] values, int count, int length) where T : struct => Each(length, i => i < count ? values[i] : default);

	private static uint Ror(uint value, int count) => (value >> count) | (value << (32 - count));
	private static float Float(uint bits) => BitConverter.Int32BitsToSingle((int)bits);

	private static string X86Classes()
	{
		string classes = "";
		if (F16c.IsSupported) classes += " f16c";
		if (Sha.IsSupported) classes += " sha";
		if (Vaes.IsSupported) classes += " vaes";
		if (Vaes.V512.IsSupported) classes += " vaes.v512";
		if (Avx512Ifma.IsSupported) classes += " avx512ifma";
		if (AvxIfma.IsSupported) classes += " avxifma";
		if (Avx512Bitalg.IsSupported) classes += " avx512bitalg";
		if (Avx512Vpopcntdq.IsSupported) classes += " avx512vpopcntdq";
		if (Avx512Vp2intersect.IsSupported) classes += " avx512vp2intersect";
		if (Avx512Bf16.IsSupported) classes += " avx512bf16";
		if (Sha512.IsSupported) classes += " x86-sha512";
		if (Sm3.IsSupported) classes += " x86-sm3";
		if (Sm4.IsSupported) classes += " x86-sm4";
		if (AvxNeConvert.IsSupported) classes += " avxneconvert";

		// F16C is part of the level that has AVX2, and Vaes never comes without the class Aes
		Check("F16c goes by Avx2", CompiledByIL2X && Avx2.IsSupported, F16c.IsSupported);
		Check("Vaes has Aes", Vaes.IsSupported, Vaes.IsSupported && Aes.IsSupported);
		Check("Vaes.V512 goes by Vaes and Avx512F", Vaes.IsSupported && Avx512F.IsSupported, Vaes.V512.IsSupported);
		// the classes for 128 and 256 bit vectors and for 64 bit processes say what their outer class says
		Check("Avx512Ifma.VL", Avx512Ifma.IsSupported, Avx512Ifma.VL.IsSupported);
		Check("Avx512Bitalg.VL", Avx512Bitalg.IsSupported, Avx512Bitalg.VL.IsSupported);
		Check("Avx512Vpopcntdq.VL", Avx512Vpopcntdq.IsSupported, Avx512Vpopcntdq.VL.IsSupported);
		Check("Avx512Vp2intersect.VL", Avx512Vp2intersect.IsSupported, Avx512Vp2intersect.VL.IsSupported);
		Check("Avx512Bf16.VL", Avx512Bf16.IsSupported, Avx512Bf16.VL.IsSupported);
		bool wide = Environment.Is64BitProcess;
		Check("F16c.X64", F16c.IsSupported && wide, F16c.X64.IsSupported);
		Check("Sha.X64", Sha.IsSupported && wide, Sha.X64.IsSupported);
		Check("Vaes.X64", Vaes.IsSupported && wide, Vaes.X64.IsSupported);
		Check("Avx512Ifma.X64", Avx512Ifma.IsSupported && wide, Avx512Ifma.X64.IsSupported);
		Check("AvxIfma.X64", AvxIfma.IsSupported && wide, AvxIfma.X64.IsSupported);
		Check("Avx512Bitalg.X64", Avx512Bitalg.IsSupported && wide, Avx512Bitalg.X64.IsSupported);
		Check("Avx512Vpopcntdq.X64", Avx512Vpopcntdq.IsSupported && wide, Avx512Vpopcntdq.X64.IsSupported);
		Check("Avx512Vp2intersect.X64", Avx512Vp2intersect.IsSupported && wide, Avx512Vp2intersect.X64.IsSupported);
		Check("Avx512Bf16.X64", Avx512Bf16.IsSupported && wide, Avx512Bf16.X64.IsSupported);
		Check("Sha512.X64", Sha512.IsSupported && wide, Sha512.X64.IsSupported);
		Check("Sm3.X64", Sm3.IsSupported && wide, Sm3.X64.IsSupported);
		Check("Sm4.X64", Sm4.IsSupported && wide, Sm4.X64.IsSupported);
		Check("AvxNeConvert.X64", AvxNeConvert.IsSupported && wide, AvxNeConvert.X64.IsSupported);
		return classes;
	}

	private static void TestX86()
	{
		TestF16c();
		TestSha();
		TestVaes();
		TestIfma();
		TestBitalg();
		TestVpopcntdq();
		TestVp2intersect();
		TestAvx512Bf16();
		TestX86Sha512();
		TestX86Sm3();
		TestX86Sm4();
		TestAvxNeConvert();
	}

	// ---- F16c: half precision numbers ----

	/// <summary>A half precision number as a float, which has every such number.</summary>
	private static float FromHalf(ushort half)
	{
		uint sign = (uint)half >> 15 << 31, fraction = (uint)half & 0x3FF;
		int exponent = half >> 10 & 31;
		if (exponent == 31) return Float(sign | 0x7F800000 | (fraction != 0 ? 0x400000 | fraction << 13 : 0));
		if (exponent == 0) return Float(sign | (uint)BitConverter.SingleToInt32Bits(fraction * (1f / 16777216f)));
		return Float(sign | (uint)(exponent + 112) << 23 | fraction << 13);
	}

	/// <summary>
	/// A float as a half precision number, rounded to the nearest one and to the even one of two (mode 0 and
	/// 4), down (1), up (2) or toward zero (3).
	/// </summary>
	private static ushort ToHalf(float value, int mode)
	{
		uint bits = (uint)BitConverter.SingleToInt32Bits(value);
		bool negative = bits >> 31 != 0;
		int exponent = (int)(bits >> 23 & 0xFF);
		uint fraction = bits & 0x7FFFFF;
		int top = negative ? 0x8000 : 0;
		if (exponent == 255) return (ushort)(top | 0x7C00 | (fraction != 0 ? 0x200 | (int)(fraction >> 13) : 0));
		// the float is digits * 2^power
		ulong digits = exponent == 0 ? fraction : fraction | 0x800000;
		int power = (exponent == 0 ? 1 : exponent) - 150;
		if (digits == 0) return (ushort)top;
		// a half precision number from 2^e up is a multiple of 2^(e - 10), and none is finer than 2^-24
		int unit = Math.Max(63 - BitOperations.LeadingZeroCount(digits) + power, -14) - 10;
		int dropped = unit - power;
		ulong kept = dropped < 64 ? digits >> dropped : 0;
		ulong lost = dropped < 64 ? digits & ((1ul << dropped) - 1) : digits;
		ulong middle = dropped < 64 ? 1ul << (dropped - 1) : ulong.MaxValue;
		bool up = mode switch
		{
			1 => negative && lost != 0,
			2 => !negative && lost != 0,
			3 => false,
			_ => lost > middle || (lost == middle && (kept & 1) != 0),
		};
		if (up) kept++;
		if (kept == 2048) { kept = 1024; unit++; }
		if (kept < 1024) return (ushort)(top | (int)kept);
		if (unit + 25 >= 31)
		{
			// too large: infinity, or the largest number where the mode rounds toward zero on this side
			bool largest = mode == 3 || (mode == 1 && !negative) || (mode == 2 && negative);
			return (ushort)(top | (largest ? 0x7BFF : 0x7C00));
		}
		return (ushort)(top | (unit + 25) << 10 | (int)(kept - 1024));
	}

	private static Vector128<ushort> ToHalf(Vector256<float> value, int mode) => mode switch
	{
		0 => F16c.ConvertToVector128Half(value, 0),
		1 => F16c.ConvertToVector128Half(value, 1),
		2 => F16c.ConvertToVector128Half(value, 2),
		3 => F16c.ConvertToVector128Half(value, 3),
		_ => F16c.ConvertToVector128Half(value, 4),
	};

	private static Vector128<ushort> ToHalf(Vector128<float> value, int mode) => mode switch
	{
		0 => F16c.ConvertToVector128Half(value, 0),
		1 => F16c.ConvertToVector128Half(value, 1),
		2 => F16c.ConvertToVector128Half(value, 2),
		3 => F16c.ConvertToVector128Half(value, 3),
		_ => F16c.ConvertToVector128Half(value, 4),
	};

	// zero, one, the largest number, the smallest ones, infinities and NaNs
	private static readonly ushort[] halves = { 0x0000, 0x8000, 0x3C00, 0xC000, 0x7BFF, 0x0001, 0x03FF, 0x0400, 0x7C00, 0xFC00, 0x7E00, 0x3555, 0x8001, 0x7C01, 0xB8CD, 0x4248 };

	// floats on both sides of what half precision has: ties, the largest number and what lies above it, the
	// smallest numbers and what lies below them, infinities and NaNs
	private static readonly uint[] floatsForHalves =
	{
		0x00000000, 0x80000000, 0x3F800000, 0xC0000000, 0x477FE000, 0x477FF000, 0x477FEFFF, 0x2EDBE6FF,
		0x33800000, 0x33000000, 0x33000001, 0x3F802000, 0x3F801000, 0x3F803000, 0xBF801000, 0x40490FDB,
		0x501502F9, 0xD01502F9, 0x7F800000, 0xFF800000, 0x7FC00000, 0xFFC00000, 0x7F800001, 0x3DCCCCCD,
		0xBDCCCCCD, 0x00000001, 0x38800000, 0x387FC000, 0x387FE000, 0x33C00000, 0x7F7FFFFF, 0x80000001,
	};

	private static void TestF16c()
	{
		Console.WriteLine("---- half precision (F16C) ----");
		float[] widened = Expect("half precision numbers as floats", Each(16, i => FromHalf(halves[i])));
		float[] floats = Each(32, i => Float(floatsForHalves[i]));
		string[] modes = { "to the nearest", "down", "up", "toward zero", "in the mode of the thread" };
		ushort[][] narrowed = Each(5, mode => ExpectHex("floats as half precision numbers, " + modes[mode], Each(32, i => ToHalf(floats[i], mode))));
		// what the conversion keeps of a number that half precision has: all of it
		ExpectHex("there and back", Each(16, i => ToHalf(FromHalf(halves[i]), 0)));

		if (F16c.IsSupported)
		{
			Agree("F16c.ConvertToVector256Single", Part(widened, 0, 8), Elements(F16c.ConvertToVector256Single(Vector128.Create(halves, 0))));
			Agree("F16c.ConvertToVector256Single upper", Part(widened, 8, 8), Elements(F16c.ConvertToVector256Single(Vector128.Create(halves, 8))));
			Agree("F16c.ConvertToVector128Single", Part(widened, 8, 4), Elements(F16c.ConvertToVector128Single(Vector128.Create(halves, 8))));
			for (int mode = 0; mode < 5; mode++)
			{
				for (int at = 0; at < 32; at += 8)
				{
					Agree("F16c.ConvertToVector128Half of 8, mode " + mode.ToString() + " at " + at.ToString(), Part(narrowed[mode], at, 8), Elements(ToHalf(Vector256.Create(floats, at), mode)));
					Agree("F16c.ConvertToVector128Half of 4, mode " + mode.ToString() + " at " + at.ToString(), Low(Part(narrowed[mode], at, 4), 4, 8), Elements(ToHalf(Vector128.Create(floats, at), mode)));
				}
			}
		}
	}

	// ---- Sha: the instructions for SHA-1 and SHA-256; a vector is its four numbers, the lowest first ----

	private static uint[] PlainSha1Message1(uint[] a, uint[] b) => new[] { b[2] ^ a[0], b[3] ^ a[1], a[0] ^ a[2], a[1] ^ a[3] };

	private static uint[] PlainSha1Message2(uint[] a, uint[] b)
	{
		uint w16 = Rol(a[3] ^ b[2], 1), w17 = Rol(a[2] ^ b[1], 1), w18 = Rol(a[1] ^ b[0], 1);
		return new[] { Rol(a[0] ^ w16, 1), w18, w17, w16 };
	}

	private static uint[] PlainSha1NextE(uint[] a, uint[] b) => new[] { b[0], b[1], b[2], b[3] + Rol(a[3], 30) };

	private static uint[] PlainSha1Rounds(uint[] state, uint[] message, int function)
	{
		uint a = state[3], b = state[2], c = state[1], d = state[0], e = 0;
		uint constant = function switch { 0 => 0x5A827999, 1 => 0x6ED9EBA1, 2 => 0x8F1BBCDC, _ => 0xCA62C1D6 };
		for (int i = 0; i < 4; i++)
		{
			uint mixed = function switch { 0 => (b & c) ^ (~b & d), 2 => (b & c) ^ (b & d) ^ (c & d), _ => b ^ c ^ d };
			uint next = mixed + Rol(a, 5) + message[3 - i] + e + constant;
			e = d; d = c; c = Rol(b, 30); b = a; a = next;
		}
		return new[] { d, c, b, a };
	}

	private static uint SmallSigma0(uint x) => Ror(x, 7) ^ Ror(x, 18) ^ (x >> 3);
	private static uint SmallSigma1(uint x) => Ror(x, 17) ^ Ror(x, 19) ^ (x >> 10);

	private static uint[] PlainSha256Message1(uint[] a, uint[] b) => new[] { a[0] + SmallSigma0(a[1]), a[1] + SmallSigma0(a[2]), a[2] + SmallSigma0(a[3]), a[3] + SmallSigma0(b[0]) };

	private static uint[] PlainSha256Message2(uint[] a, uint[] b)
	{
		uint w16 = a[0] + SmallSigma1(b[2]), w17 = a[1] + SmallSigma1(b[3]);
		return new[] { w16, w17, a[2] + SmallSigma1(w16), a[3] + SmallSigma1(w17) };
	}

	/// <summary>Two rounds of SHA-256: the first vector holds C, D, G, H, the second A, B, E, F, the third the two words.</summary>
	private static uint[] PlainSha256Rounds(uint[] state, uint[] other, uint[] words)
	{
		uint a = other[3], b = other[2], c = state[3], d = state[2], e = other[1], f = other[0], g = state[1], h = state[0];
		for (int i = 0; i < 2; i++)
		{
			uint sum = ((e & f) ^ (~e & g)) + (Ror(e, 6) ^ Ror(e, 11) ^ Ror(e, 25)) + words[i] + h;
			uint next = sum + ((a & b) ^ (a & c) ^ (b & c)) + (Ror(a, 2) ^ Ror(a, 13) ^ Ror(a, 22));
			h = g; g = f; f = e; e = sum + d; d = c; c = b; b = a; a = next;
		}
		return new[] { f, e, b, a };
	}

	private static void TestSha()
	{
		Console.WriteLine("---- SHA-1 and SHA-256 (x86) ----");
		uint[] a = Each(4, i => (uint)Next()), b = Each(4, i => (uint)Next()), c = Each(4, i => (uint)Next());
		uint[] message1 = ExpectHex("SHA-1 message, first step", PlainSha1Message1(a, b));
		uint[] message2 = ExpectHex("SHA-1 message, last step", PlainSha1Message2(a, b));
		uint[] nextE = ExpectHex("SHA-1 next E", PlainSha1NextE(a, b));
		uint[][] rounds = Each(4, function => ExpectHex("SHA-1 four rounds, function " + function.ToString(), PlainSha1Rounds(a, b, function)));
		uint[] wide1 = ExpectHex("SHA-256 message, first step", PlainSha256Message1(a, b));
		uint[] wide2 = ExpectHex("SHA-256 message, last step", PlainSha256Message2(a, b));
		uint[] wideRounds = ExpectHex("SHA-256 two rounds", PlainSha256Rounds(a, b, c));

		if (Sha.IsSupported)
		{
			Vector128<uint> av = Vector128.Create(a), bv = Vector128.Create(b), cv = Vector128.Create(c);
			Check("Sha.Sha1MessageSchedule1", message1, Sha.Sha1MessageSchedule1(av, bv));
			Check("Sha.Sha1MessageSchedule2", message2, Sha.Sha1MessageSchedule2(av, bv));
			Check("Sha.Sha1NextE", nextE, Sha.Sha1NextE(av, bv));
			Check("Sha.Sha1FourRounds 0", rounds[0], Sha.Sha1FourRounds(av, bv, 0));
			Check("Sha.Sha1FourRounds 1", rounds[1], Sha.Sha1FourRounds(av, bv, 1));
			Check("Sha.Sha1FourRounds 2", rounds[2], Sha.Sha1FourRounds(av, bv, 2));
			Check("Sha.Sha1FourRounds 3", rounds[3], Sha.Sha1FourRounds(av, bv, 3));
			Check("Sha.Sha256MessageSchedule1", wide1, Sha.Sha256MessageSchedule1(av, bv));
			Check("Sha.Sha256MessageSchedule2", wide2, Sha.Sha256MessageSchedule2(av, bv));
			Check("Sha.Sha256TwoRounds", wideRounds, Sha.Sha256TwoRounds(av, bv, cv));
		}
	}

	// ---- Vaes: a round of AES on every 16 bytes ----

	private static byte[] Added(byte[] value, byte[] key) => Each(value.Length, i => (byte)(value[i] ^ key[i]));

	private static byte[] Blocks(byte[] value, byte[] key, Func<byte[], byte[], byte[]> round)
	{
		byte[] result = new byte[value.Length];
		for (int at = 0; at < value.Length; at += 16) Array.Copy(round(Part(value, at, 16), Part(key, at, 16)), 0, result, at, 16);
		return result;
	}

	private static ulong[] Numbers(byte[] bytes) => Each(bytes.Length / 8, at =>
	{
		ulong number = 0;
		for (int i = 7; i >= 0; i--) number = number << 8 | bytes[8 * at + i];
		return number;
	});

	private static void TestVaes()
	{
		Console.WriteLine("---- AES on wider vectors (VAES) ----");
		byte[] box = Each(256, i => Substituted((byte)i));
		byte[] boxBack = new byte[256];
		for (int i = 0; i < 256; i++) boxBack[box[i]] = (byte)i;
		byte[] none = new byte[16];
		byte[] value = Each(64, i => (byte)Next()), key = Each(64, i => (byte)Next());
		// a round of x86: the rows are shifted, the bytes substituted, the columns mixed (not in the last round), the key added
		byte[] encrypted = Blocks(value, key, (v, k) => Added(Mixed(Encrypted(v, none, box), 2, 3, 1, 1), k));
		byte[] encryptedLast = Blocks(value, key, (v, k) => Added(Encrypted(v, none, box), k));
		byte[] decrypted = Blocks(value, key, (v, k) => Added(Mixed(Decrypted(v, none, boxBack), 14, 11, 13, 9), k));
		byte[] decryptedLast = Blocks(value, key, (v, k) => Added(Decrypted(v, none, boxBack), k));
		ExpectHex("round of encryption", Numbers(encrypted));
		ExpectHex("last round of encryption", Numbers(encryptedLast));
		ExpectHex("round of decryption", Numbers(decrypted));
		ExpectHex("last round of decryption", Numbers(decryptedLast));

		if (Vaes.IsSupported)
		{
			Vector256<byte> v = Vector256.Create(value, 0), k = Vector256.Create(key, 0);
			Agree("Vaes.Encrypt", Part(encrypted, 0, 32), Elements(Vaes.Encrypt(v, k)));
			Agree("Vaes.EncryptLast", Part(encryptedLast, 0, 32), Elements(Vaes.EncryptLast(v, k)));
			Agree("Vaes.Decrypt", Part(decrypted, 0, 32), Elements(Vaes.Decrypt(v, k)));
			Agree("Vaes.DecryptLast", Part(decryptedLast, 0, 32), Elements(Vaes.DecryptLast(v, k)));
			// one block is what the class Aes computes
			Agree("Aes.Encrypt", Part(encrypted, 0, 16), Elements(Aes.Encrypt(Vector128.Create(value, 0), Vector128.Create(key, 0))));
		}
		if (Vaes.V512.IsSupported)
		{
			Vector512<byte> v = Vector512.Create(value), k = Vector512.Create(key);
			Agree("Vaes.V512.Encrypt", encrypted, Elements(Vaes.V512.Encrypt(v, k)));
			Agree("Vaes.V512.EncryptLast", encryptedLast, Elements(Vaes.V512.EncryptLast(v, k)));
			Agree("Vaes.V512.Decrypt", decrypted, Elements(Vaes.V512.Decrypt(v, k)));
			Agree("Vaes.V512.DecryptLast", decryptedLast, Elements(Vaes.V512.DecryptLast(v, k)));
		}
	}

	// ---- Avx512Ifma and AvxIfma: products of numbers of 52 bits ----

	private static void TestIfma()
	{
		Console.WriteLine("---- products of 52 bits (IFMA) ----");
		const ulong low52 = (1ul << 52) - 1;
		// numbers of 64 bits: the instruction takes the low 52 of each factor
		ulong[] addend = Each(8, i => Next()), left = Each(8, i => Next()), right = Each(8, i => Next());
		left[7] = ulong.MaxValue; right[7] = ulong.MaxValue; addend[7] = ulong.MaxValue;
		ulong[] low = ExpectHex("low 52 bits of the products, added", Each(8, i =>
		{
			Math.BigMul(left[i] & low52, right[i] & low52, out ulong lower);
			return addend[i] + (lower & low52);
		}));
		ulong[] high = ExpectHex("high 52 bits of the products, added", Each(8, i =>
		{
			ulong upper = Math.BigMul(left[i] & low52, right[i] & low52, out ulong lower);
			return addend[i] + (upper << 12 | lower >> 52);
		}));

		if (Avx512Ifma.IsSupported)
		{
			Agree("Avx512Ifma.MultiplyAdd52Low", low, Elements(Avx512Ifma.MultiplyAdd52Low(Vector512.Create(addend), Vector512.Create(left), Vector512.Create(right))));
			Agree("Avx512Ifma.MultiplyAdd52High", high, Elements(Avx512Ifma.MultiplyAdd52High(Vector512.Create(addend), Vector512.Create(left), Vector512.Create(right))));
			Agree("Avx512Ifma.VL.MultiplyAdd52Low 256", Part(low, 4, 4), Elements(Avx512Ifma.VL.MultiplyAdd52Low(Vector256.Create(addend, 4), Vector256.Create(left, 4), Vector256.Create(right, 4))));
			Agree("Avx512Ifma.VL.MultiplyAdd52High 256", Part(high, 4, 4), Elements(Avx512Ifma.VL.MultiplyAdd52High(Vector256.Create(addend, 4), Vector256.Create(left, 4), Vector256.Create(right, 4))));
			Agree("Avx512Ifma.VL.MultiplyAdd52Low 128", Part(low, 6, 2), Elements(Avx512Ifma.VL.MultiplyAdd52Low(Vector128.Create(addend, 6), Vector128.Create(left, 6), Vector128.Create(right, 6))));
			Agree("Avx512Ifma.VL.MultiplyAdd52High 128", Part(high, 6, 2), Elements(Avx512Ifma.VL.MultiplyAdd52High(Vector128.Create(addend, 6), Vector128.Create(left, 6), Vector128.Create(right, 6))));
		}
		if (AvxIfma.IsSupported)
		{
			Agree("AvxIfma.MultiplyAdd52Low 256", Part(low, 4, 4), Elements(AvxIfma.MultiplyAdd52Low(Vector256.Create(addend, 4), Vector256.Create(left, 4), Vector256.Create(right, 4))));
			Agree("AvxIfma.MultiplyAdd52High 256", Part(high, 4, 4), Elements(AvxIfma.MultiplyAdd52High(Vector256.Create(addend, 4), Vector256.Create(left, 4), Vector256.Create(right, 4))));
			Agree("AvxIfma.MultiplyAdd52Low 128", Part(low, 6, 2), Elements(AvxIfma.MultiplyAdd52Low(Vector128.Create(addend, 6), Vector128.Create(left, 6), Vector128.Create(right, 6))));
			Agree("AvxIfma.MultiplyAdd52High 128", Part(high, 6, 2), Elements(AvxIfma.MultiplyAdd52High(Vector128.Create(addend, 6), Vector128.Create(left, 6), Vector128.Create(right, 6))));
		}
	}

	// ---- Avx512Bitalg and Avx512Vpopcntdq: bit counts, and the bit shuffle ----

	private static void TestBitalg()
	{
		Console.WriteLine("---- bit counts of bytes and 16 bit numbers, bit shuffle (AVX-512 BITALG) ----");
		byte[] bytes = Each(64, i => (byte)Next());
		bytes[0] = 0; bytes[1] = 0xFF;
		ushort[] shorts = Each(32, i => (ushort)Next());
		shorts[0] = 0; shorts[1] = 0xFFFF;
		byte[] byteCounts = Expect("bits set in bytes", Each(64, i => (byte)BitOperations.PopCount(bytes[i])));
		ushort[] shortCounts = Expect("bits set in 16 bit numbers", Each(32, i => (ushort)BitOperations.PopCount(shorts[i])));
		// every byte of the indices picks a bit of the 64 bit number at its place, by its low six bits
		ulong[] numbers = Each(8, i => Next());
		byte[] indices = Each(64, i => (byte)Next());
		byte[] picked = Each(64, i => (byte)((numbers[i / 8] >> (indices[i] & 63) & 1) != 0 ? 0xFF : 0));
		ExpectHex("bits picked, as a mask", Numbers(picked));

		if (Avx512Bitalg.IsSupported)
		{
			Agree("Avx512Bitalg.PopCount byte", byteCounts, Elements(Avx512Bitalg.PopCount(Vector512.Create(bytes))));
			Agree("Avx512Bitalg.PopCount sbyte", byteCounts, Elements(Avx512Bitalg.PopCount(Vector512.Create(bytes).AsSByte()).AsByte()));
			Agree("Avx512Bitalg.PopCount ushort", shortCounts, Elements(Avx512Bitalg.PopCount(Vector512.Create(shorts))));
			Agree("Avx512Bitalg.PopCount short", shortCounts, Elements(Avx512Bitalg.PopCount(Vector512.Create(shorts).AsInt16()).AsUInt16()));
			Agree("Avx512Bitalg.ShuffleBits", picked, Elements(Avx512Bitalg.ShuffleBits(Vector512.Create(numbers), Vector512.Create(indices))));
			Agree("Avx512Bitalg.VL.PopCount byte 256", Part(byteCounts, 32, 32), Elements(Avx512Bitalg.VL.PopCount(Vector256.Create(bytes, 32))));
			Agree("Avx512Bitalg.VL.PopCount sbyte 256", Part(byteCounts, 32, 32), Elements(Avx512Bitalg.VL.PopCount(Vector256.Create(bytes, 32).AsSByte()).AsByte()));
			Agree("Avx512Bitalg.VL.PopCount ushort 256", Part(shortCounts, 16, 16), Elements(Avx512Bitalg.VL.PopCount(Vector256.Create(shorts, 16))));
			Agree("Avx512Bitalg.VL.PopCount short 256", Part(shortCounts, 16, 16), Elements(Avx512Bitalg.VL.PopCount(Vector256.Create(shorts, 16).AsInt16()).AsUInt16()));
			Agree("Avx512Bitalg.VL.ShuffleBits 256", Part(picked, 32, 32), Elements(Avx512Bitalg.VL.ShuffleBits(Vector256.Create(numbers, 4), Vector256.Create(indices, 32))));
			Agree("Avx512Bitalg.VL.PopCount byte 128", Part(byteCounts, 0, 16), Elements(Avx512Bitalg.VL.PopCount(Vector128.Create(bytes, 0))));
			Agree("Avx512Bitalg.VL.PopCount sbyte 128", Part(byteCounts, 0, 16), Elements(Avx512Bitalg.VL.PopCount(Vector128.Create(bytes, 0).AsSByte()).AsByte()));
			Agree("Avx512Bitalg.VL.PopCount ushort 128", Part(shortCounts, 0, 8), Elements(Avx512Bitalg.VL.PopCount(Vector128.Create(shorts, 0))));
			Agree("Avx512Bitalg.VL.PopCount short 128", Part(shortCounts, 0, 8), Elements(Avx512Bitalg.VL.PopCount(Vector128.Create(shorts, 0).AsInt16()).AsUInt16()));
			Agree("Avx512Bitalg.VL.ShuffleBits 128", Part(picked, 16, 16), Elements(Avx512Bitalg.VL.ShuffleBits(Vector128.Create(numbers, 2), Vector128.Create(indices, 16))));
		}
	}

	private static void TestVpopcntdq()
	{
		Console.WriteLine("---- bit counts of 32 and 64 bit numbers (AVX-512 VPOPCNTDQ) ----");
		uint[] ints = Each(16, i => (uint)Next());
		ints[0] = 0; ints[1] = uint.MaxValue;
		ulong[] longs = Each(8, i => Next());
		longs[0] = 0; longs[1] = ulong.MaxValue;
		uint[] intCounts = Expect("bits set in 32 bit numbers", Each(16, i => (uint)BitOperations.PopCount(ints[i])));
		ulong[] longCounts = Expect("bits set in 64 bit numbers", Each(8, i => (ulong)BitOperations.PopCount(longs[i])));

		if (Avx512Vpopcntdq.IsSupported)
		{
			Agree("Avx512Vpopcntdq.PopCount uint", intCounts, Elements(Avx512Vpopcntdq.PopCount(Vector512.Create(ints))));
			Agree("Avx512Vpopcntdq.PopCount int", intCounts, Elements(Avx512Vpopcntdq.PopCount(Vector512.Create(ints).AsInt32()).AsUInt32()));
			Agree("Avx512Vpopcntdq.PopCount ulong", longCounts, Elements(Avx512Vpopcntdq.PopCount(Vector512.Create(longs))));
			Agree("Avx512Vpopcntdq.PopCount long", longCounts, Elements(Avx512Vpopcntdq.PopCount(Vector512.Create(longs).AsInt64()).AsUInt64()));
			Agree("Avx512Vpopcntdq.VL.PopCount uint 256", Part(intCounts, 0, 8), Elements(Avx512Vpopcntdq.VL.PopCount(Vector256.Create(ints, 0))));
			Agree("Avx512Vpopcntdq.VL.PopCount int 256", Part(intCounts, 0, 8), Elements(Avx512Vpopcntdq.VL.PopCount(Vector256.Create(ints, 0).AsInt32()).AsUInt32()));
			Agree("Avx512Vpopcntdq.VL.PopCount ulong 256", Part(longCounts, 0, 4), Elements(Avx512Vpopcntdq.VL.PopCount(Vector256.Create(longs, 0))));
			Agree("Avx512Vpopcntdq.VL.PopCount long 256", Part(longCounts, 0, 4), Elements(Avx512Vpopcntdq.VL.PopCount(Vector256.Create(longs, 0).AsInt64()).AsUInt64()));
			Agree("Avx512Vpopcntdq.VL.PopCount uint 128", Part(intCounts, 0, 4), Elements(Avx512Vpopcntdq.VL.PopCount(Vector128.Create(ints, 0))));
			Agree("Avx512Vpopcntdq.VL.PopCount int 128", Part(intCounts, 0, 4), Elements(Avx512Vpopcntdq.VL.PopCount(Vector128.Create(ints, 0).AsInt32()).AsUInt32()));
			Agree("Avx512Vpopcntdq.VL.PopCount ulong 128", Part(longCounts, 0, 2), Elements(Avx512Vpopcntdq.VL.PopCount(Vector128.Create(longs, 0))));
			Agree("Avx512Vpopcntdq.VL.PopCount long 128", Part(longCounts, 0, 2), Elements(Avx512Vpopcntdq.VL.PopCount(Vector128.Create(longs, 0).AsInt64()).AsUInt64()));
		}
	}

	// ---- Avx512Vp2intersect: which elements of two vectors the other one has too ----

	private static T[] Found<T>(T[] values, T[] others, T all) where T : struct
	{
		return Each(values.Length, i =>
		{
			for (int j = 0; j < others.Length; j++)
			{
				if (EqualityComparer<T>.Default.Equals(values[i], others[j])) return all;
			}
			return default(T);
		});
	}

	private static void TestVp2intersect()
	{
		Console.WriteLine("---- elements two vectors share (AVX-512 VP2INTERSECT) ----");
		// few different numbers, so that some are in both vectors
		int[] left = Each(16, i => (int)(Next() % 24) - 4), right = Each(16, i => (int)(Next() % 24) - 4);
		long[] wideLeft = Each(8, i => (long)(Next() % 12) - 2), wideRight = Each(8, i => (long)(Next() % 12) - 2);
		Expect("left", left);
		Expect("right", right);
		int[][] found = new int[6][];
		long[][] wideFound = new long[6][];
		int[] sizes = { 16, 8, 4 };
		for (int size = 0; size < 3; size++)
		{
			int count = sizes[size];
			int[] l = Part(left, 0, count), r = Part(right, 0, count);
			found[2 * size] = Expect("of the first " + count.ToString() + ", left ones the right has", Found(l, r, -1));
			found[2 * size + 1] = Expect("of the first " + count.ToString() + ", right ones the left has", Found(r, l, -1));
		}
		Expect("left of 64 bits", wideLeft);
		Expect("right of 64 bits", wideRight);
		for (int size = 0; size < 3; size++)
		{
			int count = sizes[size] / 2;
			long[] l = Part(wideLeft, 0, count), r = Part(wideRight, 0, count);
			wideFound[2 * size] = Expect("of the first " + count.ToString() + ", left ones the right has", Found(l, r, -1L));
			wideFound[2 * size + 1] = Expect("of the first " + count.ToString() + ", right ones the left has", Found(r, l, -1L));
		}

		if (Avx512Vp2intersect.IsSupported)
		{
			var both = Avx512Vp2intersect.Intersect(Vector512.Create(left), Vector512.Create(right));
			Agree("Avx512Vp2intersect.Intersect int, left", found[0], Elements(both.Left));
			Agree("Avx512Vp2intersect.Intersect int, right", found[1], Elements(both.Right));
			var unsigned = Avx512Vp2intersect.Intersect(Vector512.Create(left).AsUInt32(), Vector512.Create(right).AsUInt32());
			Agree("Avx512Vp2intersect.Intersect uint, left", found[0], Elements(unsigned.Left.AsInt32()));
			Agree("Avx512Vp2intersect.Intersect uint, right", found[1], Elements(unsigned.Right.AsInt32()));
			var both256 = Avx512Vp2intersect.VL.Intersect(Vector256.Create(left, 0), Vector256.Create(right, 0));
			Agree("Avx512Vp2intersect.VL.Intersect int 256, left", found[2], Elements(both256.Left));
			Agree("Avx512Vp2intersect.VL.Intersect int 256, right", found[3], Elements(both256.Right));
			var unsigned256 = Avx512Vp2intersect.VL.Intersect(Vector256.Create(left, 0).AsUInt32(), Vector256.Create(right, 0).AsUInt32());
			Agree("Avx512Vp2intersect.VL.Intersect uint 256, left", found[2], Elements(unsigned256.Left.AsInt32()));
			Agree("Avx512Vp2intersect.VL.Intersect uint 256, right", found[3], Elements(unsigned256.Right.AsInt32()));
			var both128 = Avx512Vp2intersect.VL.Intersect(Vector128.Create(left, 0), Vector128.Create(right, 0));
			Agree("Avx512Vp2intersect.VL.Intersect int 128, left", found[4], Elements(both128.Left));
			Agree("Avx512Vp2intersect.VL.Intersect int 128, right", found[5], Elements(both128.Right));
			var unsigned128 = Avx512Vp2intersect.VL.Intersect(Vector128.Create(left, 0).AsUInt32(), Vector128.Create(right, 0).AsUInt32());
			Agree("Avx512Vp2intersect.VL.Intersect uint 128, left", found[4], Elements(unsigned128.Left.AsInt32()));
			Agree("Avx512Vp2intersect.VL.Intersect uint 128, right", found[5], Elements(unsigned128.Right.AsInt32()));

			var wide = Avx512Vp2intersect.Intersect(Vector512.Create(wideLeft), Vector512.Create(wideRight));
			Agree("Avx512Vp2intersect.Intersect long, left", wideFound[0], Elements(wide.Left));
			Agree("Avx512Vp2intersect.Intersect long, right", wideFound[1], Elements(wide.Right));
			var wideUnsigned = Avx512Vp2intersect.Intersect(Vector512.Create(wideLeft).AsUInt64(), Vector512.Create(wideRight).AsUInt64());
			Agree("Avx512Vp2intersect.Intersect ulong, left", wideFound[0], Elements(wideUnsigned.Left.AsInt64()));
			Agree("Avx512Vp2intersect.Intersect ulong, right", wideFound[1], Elements(wideUnsigned.Right.AsInt64()));
			var wide256 = Avx512Vp2intersect.VL.Intersect(Vector256.Create(wideLeft, 0), Vector256.Create(wideRight, 0));
			Agree("Avx512Vp2intersect.VL.Intersect long 256, left", wideFound[2], Elements(wide256.Left));
			Agree("Avx512Vp2intersect.VL.Intersect long 256, right", wideFound[3], Elements(wide256.Right));
			var wideUnsigned256 = Avx512Vp2intersect.VL.Intersect(Vector256.Create(wideLeft, 0).AsUInt64(), Vector256.Create(wideRight, 0).AsUInt64());
			Agree("Avx512Vp2intersect.VL.Intersect ulong 256, left", wideFound[2], Elements(wideUnsigned256.Left.AsInt64()));
			Agree("Avx512Vp2intersect.VL.Intersect ulong 256, right", wideFound[3], Elements(wideUnsigned256.Right.AsInt64()));
			var wide128 = Avx512Vp2intersect.VL.Intersect(Vector128.Create(wideLeft, 0), Vector128.Create(wideRight, 0));
			Agree("Avx512Vp2intersect.VL.Intersect long 128, left", wideFound[4], Elements(wide128.Left));
			Agree("Avx512Vp2intersect.VL.Intersect long 128, right", wideFound[5], Elements(wide128.Right));
			var wideUnsigned128 = Avx512Vp2intersect.VL.Intersect(Vector128.Create(wideLeft, 0).AsUInt64(), Vector128.Create(wideRight, 0).AsUInt64());
			Agree("Avx512Vp2intersect.VL.Intersect ulong 128, left", wideFound[4], Elements(wideUnsigned128.Left.AsInt64()));
			Agree("Avx512Vp2intersect.VL.Intersect ulong 128, right", wideFound[5], Elements(wideUnsigned128.Right.AsInt64()));
		}
	}

	// ---- Avx512Bf16 and AvxNeConvert: BFloat16 numbers by the rules of x86 ----

	/// <summary>
	/// A float as the nearest BFloat16 number, as the instructions of x86 have it: a number below the smallest
	/// normal one is zero, and a NaN keeps its upper bits and becomes a quiet one.
	/// </summary>
	private static ushort RoundedByX86(float value)
	{
		uint bits = (uint)BitConverter.SingleToInt32Bits(value);
		if ((bits & 0x7F800000) == 0) return (ushort)(bits >> 16 & 0x8000);
		if (float.IsInfinity(value)) return (ushort)(bits >> 16);
		if (float.IsNaN(value)) return (ushort)(bits >> 16 | 0x40);
		return (ushort)((bits + 0x7FFF + ((bits >> 16) & 1)) >> 16);
	}

	/// <summary>A BFloat16 number as the dot product reads it: one below the smallest normal number is zero.</summary>
	private static float LongByX86(ushort value) => (value & 0x7F80) == 0 ? Float((uint)(value & 0x8000) << 16) : Long(value);

	// floats with ties, the largest number, numbers below the smallest normal one, infinities and NaNs
	private static readonly uint[] floatsForBFloat16 =
	{
		0x00000000, 0x80000000, 0x3F800000, 0xC0000000, 0x3F808000, 0x3F818000, 0x3F808001, 0x3F807FFF,
		0x40490FDB, 0xC0490FDB, 0x7F7FFFFF, 0x7F7F8000, 0x7F7F7FFF, 0xFF7FFFFF, 0x7F800000, 0xFF800000,
		0x7FC00000, 0xFFC00000, 0x7F800001, 0xFF812345, 0x00000001, 0x007FFFFF, 0x80000001, 0x00800000,
		0x00808000, 0x0080FFFF, 0x3DCCCCCD, 0xBDCCCCCD, 0x501502F9, 0x2EDBE6FF, 0x3EAAAAAB, 0x42F6E979,
	};

	private static void TestAvx512Bf16()
	{
		Console.WriteLine("---- BFloat16 (x86) ----");
		float[] floats = Each(32, i => Float(floatsForBFloat16[i]));
		ushort[] narrowed = ExpectHex("floats as BFloat16", Each(32, i => RoundedByX86(floats[i])));

		// numbers with few bits, so that every product and every sum below is exact; the last pair of the left
		// side is below the smallest normal number, which the instruction takes for zero
		float[] left = Each(32, i => (float)((i * 7 % 13) - 6) * 0.25f), right = Each(32, i => (float)((i * 5 % 11) - 5) * 0.5f);
		float[] addend = Each(16, i => (float)(i - 8) * 0.125f);
		ushort[] leftBits = Each(32, i => Short(left[i])), rightBits = Each(32, i => Short(right[i]));
		leftBits[30] = 0x0001; leftBits[31] = 0x807F;
		rightBits[30] = 0x7F00; rightBits[31] = 0x7F00;
		float[] dot = Expect("dot products of pairs, added", Each(16, i => addend[i] + LongByX86(leftBits[2 * i]) * LongByX86(rightBits[2 * i]) + LongByX86(leftBits[2 * i + 1]) * LongByX86(rightBits[2 * i + 1])));

		if (Avx512Bf16.IsSupported)
		{
			Agree("Avx512Bf16.ConvertToBFloat16 of two", narrowed, Elements(Avx512Bf16.ConvertToBFloat16(Vector512.Create(floats, 0), Vector512.Create(floats, 16))));
			Agree("Avx512Bf16.ConvertToBFloat16", Part(narrowed, 16, 16), Elements(Avx512Bf16.ConvertToBFloat16(Vector512.Create(floats, 16))));
			Agree("Avx512Bf16.DotProduct", dot, Elements(Avx512Bf16.DotProduct(Vector512.Create(addend), Vector512.Create(leftBits), Vector512.Create(rightBits))));
			Agree("Avx512Bf16.VL.ConvertToBFloat16 of two 256", Part(narrowed, 16, 16), Elements(Avx512Bf16.VL.ConvertToBFloat16(Vector256.Create(floats, 16), Vector256.Create(floats, 24))));
			Agree("Avx512Bf16.VL.ConvertToBFloat16 256", Part(narrowed, 16, 8), Elements(Avx512Bf16.VL.ConvertToBFloat16(Vector256.Create(floats, 16))));
			Agree("Avx512Bf16.VL.DotProduct 256", Part(dot, 8, 8), Elements(Avx512Bf16.VL.DotProduct(Vector256.Create(addend, 8), Vector256.Create(leftBits, 16), Vector256.Create(rightBits, 16))));
			Agree("Avx512Bf16.VL.ConvertToBFloat16 of two 128", Part(narrowed, 16, 8), Elements(Avx512Bf16.VL.ConvertToBFloat16(Vector128.Create(floats, 16), Vector128.Create(floats, 20))));
			Agree("Avx512Bf16.VL.ConvertToBFloat16 128", Low(Part(narrowed, 20, 4), 4, 8), Elements(Avx512Bf16.VL.ConvertToBFloat16(Vector128.Create(floats, 20))));
			Agree("Avx512Bf16.VL.DotProduct 128", Part(dot, 12, 4), Elements(Avx512Bf16.VL.DotProduct(Vector128.Create(addend, 12), Vector128.Create(leftBits, 24), Vector128.Create(rightBits, 24))));
		}
	}

	private static void TestAvxNeConvert()
	{
		Console.WriteLine("---- half precision and BFloat16 in memory (AVX-NE-CONVERT) ----");
		// BFloat16 numbers: each is the upper half of a float
		ushort[] shorts = Each(16, i => (ushort)(floatsForBFloat16[2 * i] >> 16));
		float[] even = Expect("BFloat16 at even places", Each(8, i => Long(shorts[2 * i])));
		float[] odd = Expect("BFloat16 at odd places", Each(8, i => Long(shorts[2 * i + 1])));
		float[] evenHalves = Expect("half precision at even places", Each(8, i => FromHalf(halves[2 * i])));
		float[] oddHalves = Expect("half precision at odd places", Each(8, i => FromHalf(halves[2 * i + 1])));
		float[] floats = Each(32, i => Float(floatsForBFloat16[i]));
		ushort[] narrowed = Each(32, i => RoundedByX86(floats[i]));

		if (AvxNeConvert.IsSupported) TestAvxNeConvertInMemory(shorts, even, odd, evenHalves, oddHalves, floats, narrowed);
	}

	// a method of its own: it has pointers, which not every target compiles
	private static unsafe void TestAvxNeConvertInMemory(ushort[] shorts, float[] even, float[] odd, float[] evenHalves, float[] oddHalves, float[] floats, ushort[] narrowed)
	{
		fixed (ushort* numbers = shorts, halfNumbers = halves)
		{
			Agree("AvxNeConvert.ConvertEvenBFloat16ToVector256Single", even, Elements(AvxNeConvert.ConvertEvenBFloat16ToVector256Single(numbers)));
			Agree("AvxNeConvert.ConvertOddBFloat16ToVector256Single", odd, Elements(AvxNeConvert.ConvertOddBFloat16ToVector256Single(numbers)));
			Agree("AvxNeConvert.ConvertEvenBFloat16ToVector128Single", Part(even, 4, 4), Elements(AvxNeConvert.ConvertEvenBFloat16ToVector128Single(numbers + 8)));
			Agree("AvxNeConvert.ConvertOddBFloat16ToVector128Single", Part(odd, 4, 4), Elements(AvxNeConvert.ConvertOddBFloat16ToVector128Single(numbers + 8)));
			Agree("AvxNeConvert.ConvertEvenHalfToVector256Single", evenHalves, Elements(AvxNeConvert.ConvertEvenHalfToVector256Single(halfNumbers)));
			Agree("AvxNeConvert.ConvertOddHalfToVector256Single", oddHalves, Elements(AvxNeConvert.ConvertOddHalfToVector256Single(halfNumbers)));
			Agree("AvxNeConvert.ConvertEvenHalfToVector128Single", Part(evenHalves, 4, 4), Elements(AvxNeConvert.ConvertEvenHalfToVector128Single(halfNumbers + 8)));
			Agree("AvxNeConvert.ConvertOddHalfToVector128Single", Part(oddHalves, 4, 4), Elements(AvxNeConvert.ConvertOddHalfToVector128Single(halfNumbers + 8)));
			for (int at = 0; at < 16; at++)
			{
				Agree("AvxNeConvert.BroadcastBFloat16ToVector256Single " + at.ToString(), Each(8, i => Long(shorts[at])), Elements(AvxNeConvert.BroadcastBFloat16ToVector256Single(numbers + at)));
				Agree("AvxNeConvert.BroadcastBFloat16ToVector128Single " + at.ToString(), Each(4, i => Long(shorts[at])), Elements(AvxNeConvert.BroadcastBFloat16ToVector128Single(numbers + at)));
				Agree("AvxNeConvert.BroadcastHalfToVector256Single " + at.ToString(), Each(8, i => FromHalf(halves[at])), Elements(AvxNeConvert.BroadcastHalfToVector256Single(halfNumbers + at)));
				Agree("AvxNeConvert.BroadcastHalfToVector128Single " + at.ToString(), Each(4, i => FromHalf(halves[at])), Elements(AvxNeConvert.BroadcastHalfToVector128Single(halfNumbers + at)));
			}
		}
		for (int at = 0; at < 32; at += 8)
		{
			Agree("AvxNeConvert.ConvertToBFloat16 256 at " + at.ToString(), Part(narrowed, at, 8), Elements(AvxNeConvert.ConvertToBFloat16(Vector256.Create(floats, at))));
			Agree("AvxNeConvert.ConvertToBFloat16 128 at " + at.ToString(), Low(Part(narrowed, at, 4), 4, 8), Elements(AvxNeConvert.ConvertToBFloat16(Vector128.Create(floats, at))));
		}
	}

	// ---- Sha512 of x86; a vector is its four numbers, the lowest first ----

	private static ulong[] PlainX86Sha512Message1(ulong[] a, ulong[] b) => new[] { a[0] + SmallSigma0(a[1]), a[1] + SmallSigma0(a[2]), a[2] + SmallSigma0(a[3]), a[3] + SmallSigma0(b[0]) };

	private static ulong[] PlainX86Sha512Message2(ulong[] a, ulong[] b)
	{
		ulong w16 = a[0] + SmallSigma1(b[2]), w17 = a[1] + SmallSigma1(b[3]);
		return new[] { w16, w17, a[2] + SmallSigma1(w16), a[3] + SmallSigma1(w17) };
	}

	/// <summary>Two rounds: the first vector holds C, D, G, H, the second A, B, E, F, the third the two words.</summary>
	private static ulong[] PlainX86Sha512Rounds(ulong[] state, ulong[] other, ulong[] words)
	{
		ulong a = other[3], b = other[2], c = state[3], d = state[2], e = other[1], f = other[0], g = state[1], h = state[0];
		for (int i = 0; i < 2; i++)
		{
			ulong sum = ((e & f) ^ (g & ~e)) + BigSigma1(e) + words[i] + h;
			ulong next = sum + ((a & b) ^ (a & c) ^ (b & c)) + BigSigma0(a);
			h = g; g = f; f = e; e = sum + d; d = c; c = b; b = a; a = next;
		}
		return new[] { f, e, b, a };
	}

	private static void TestX86Sha512()
	{
		Console.WriteLine("---- SHA-512 (x86) ----");
		ulong[] a = Each(4, i => Next()), b = Each(4, i => Next()), c = Each(2, i => Next());
		ulong[] message1 = ExpectHex("message, first step", PlainX86Sha512Message1(a, b));
		ulong[] message2 = ExpectHex("message, last step", PlainX86Sha512Message2(a, b));
		ulong[] rounds = ExpectHex("two rounds", PlainX86Sha512Rounds(a, b, c));

		if (Sha512.IsSupported)
		{
			Agree("Sha512.MessageSchedule1", message1, Elements(Sha512.MessageSchedule1(Vector256.Create(a), Vector128.Create(b, 0))));
			Agree("Sha512.MessageSchedule2", message2, Elements(Sha512.MessageSchedule2(Vector256.Create(a), Vector256.Create(b))));
			Agree("Sha512.TwoRounds", rounds, Elements(Sha512.TwoRounds(Vector256.Create(a), Vector256.Create(b), Vector128.Create(c))));
		}
	}

	// ---- Sm3 of x86 ----

	private static uint P1(uint x) => x ^ Rol(x, 15) ^ Rol(x, 23);

	private static uint[] PlainX86Sm3Message1(uint[] a, uint[] b, uint[] c)
	{
		return new[] { P1(a[0] ^ c[0] ^ Rol(b[0], 15)), P1(a[1] ^ c[1] ^ Rol(b[1], 15)), P1(a[2] ^ c[2] ^ Rol(b[2], 15)), P1(a[3] ^ c[3]) };
	}

	private static uint[] PlainX86Sm3Message2(uint[] a, uint[] b, uint[] c)
	{
		uint[] w = Each(4, i => Rol(b[i], 7) ^ c[i] ^ a[i]);
		w[3] ^= Rol(w[0], 6) ^ Rol(w[0], 15) ^ Rol(w[0], 30);
		return w;
	}

	private static uint[] PlainX86Sm3Rounds(uint[] first, uint[] second, uint[] words, int round)
	{
		uint a = second[3], b = second[2], c = Rol(first[3], 9), d = Rol(first[2], 9), e = second[1], f = second[0], g = Rol(first[1], 19), h = Rol(first[0], 19);
		round &= 0x3E;
		uint constant = Rol(round < 16 ? 0x79CC4519u : 0x7A879D8Au, round % 32);
		for (int i = 0; i < 2; i++)
		{
			uint s1 = Rol(Rol(a, 12) + e + constant, 7), s2 = s1 ^ Rol(a, 12);
			uint t1 = (round < 16 ? a ^ b ^ c : (a & b) | (a & c) | (b & c)) + d + s2 + (words[i] ^ words[i + 2]);
			uint t2 = (round < 16 ? e ^ f ^ g : (e & f) | (~e & g)) + h + s1 + words[i];
			d = c; c = Rol(b, 9); b = a; a = t1;
			h = g; g = Rol(f, 19); f = e; e = t2 ^ Rol(t2, 9) ^ Rol(t2, 17);
			constant = Rol(constant, 1);
		}
		return new[] { f, e, b, a };
	}

	private static void TestX86Sm3()
	{
		Console.WriteLine("---- SM3 (x86) ----");
		uint[] a = Each(4, i => (uint)Next()), b = Each(4, i => (uint)Next()), c = Each(4, i => (uint)Next());
		uint[] message1 = ExpectHex("message, first step", PlainX86Sm3Message1(a, b, c));
		uint[] message2 = ExpectHex("message, last step", PlainX86Sm3Message2(a, b, c));
		int[] at = { 0, 14, 16, 34, 62 };
		uint[][] rounds = Each(5, i => ExpectHex("two rounds from round " + at[i].ToString(), PlainX86Sm3Rounds(a, b, c, at[i])));

		if (Sm3.IsSupported)
		{
			Vector128<uint> av = Vector128.Create(a), bv = Vector128.Create(b), cv = Vector128.Create(c);
			Check("Sm3.MessageSchedule1", message1, Sm3.MessageSchedule1(av, bv, cv));
			Check("Sm3.MessageSchedule2", message2, Sm3.MessageSchedule2(av, bv, cv));
			Check("Sm3.TwoRounds 0", rounds[0], Sm3.TwoRounds(av, bv, cv, 0));
			Check("Sm3.TwoRounds 14", rounds[1], Sm3.TwoRounds(av, bv, cv, 14));
			Check("Sm3.TwoRounds 16", rounds[2], Sm3.TwoRounds(av, bv, cv, 16));
			Check("Sm3.TwoRounds 34", rounds[3], Sm3.TwoRounds(av, bv, cv, 34));
			Check("Sm3.TwoRounds 62", rounds[4], Sm3.TwoRounds(av, bv, cv, 62));
		}
	}

	// ---- Sm4 of x86 ----

	/// <summary>
	/// The substitution of SM4: the bits mixed, the inverse in the field of SM4 (its polynomial is 1F5), and the
	/// bits mixed again.
	/// </summary>
	private static byte[] Sm4Box()
	{
		static int Turned(int x)
		{
			int result = 0;
			foreach (int turn in new[] { 0, 1, 3, 6, 7 }) result ^= (x << turn | x >> 8 - turn) & 0xFF;
			return result ^ 0xD3;
		}
		static int Product(int left, int right)
		{
			int product = 0;
			for (int bit = 0; bit < 8; bit++, left = left << 1 ^ ((left & 0x80) != 0 ? 0x1F5 : 0))
			{
				if ((right >> bit & 1) != 0) product ^= left;
			}
			return product;
		}
		return Each(256, x =>
		{
			int mixed = Turned(x), inverse = 0;
			for (int candidate = 1; candidate < 256 && mixed != 0; candidate++)
			{
				if (Product(mixed, candidate) == 1) { inverse = candidate; break; }
			}
			return (byte)Turned(inverse);
		});
	}

	private static uint Substituted(uint word, byte[] box) => (uint)(box[word & 0xFF] | box[word >> 8 & 0xFF] << 8 | box[word >> 16 & 0xFF] << 16 | box[word >> 24] << 24);

	/// <summary>Four steps of SM4: of the key expansion, or of the rounds.</summary>
	private static uint[] PlainSm4(uint[] values, int valuesAt, uint[] keys, int keysAt, byte[] box, bool expansion)
	{
		uint[] x = new uint[8];
		Array.Copy(values, valuesAt, x, 0, 4);
		for (int i = 0; i < 4; i++)
		{
			uint t = Substituted(x[i + 1] ^ x[i + 2] ^ x[i + 3] ^ keys[keysAt + i], box);
			x[i + 4] = x[i] ^ (expansion ? t ^ Rol(t, 13) ^ Rol(t, 23) : t ^ Rol(t, 2) ^ Rol(t, 10) ^ Rol(t, 18) ^ Rol(t, 24));
		}
		return Part(x, 4, 4);
	}

	private static void TestX86Sm4()
	{
		Console.WriteLine("---- SM4 (x86) ----");
		byte[] box = Sm4Box();
		// the table of the standard begins d6 90 e9 fe, and the byte 53 becomes b2
		ExpectHex("substitution of 00, 01, 02, 03 and 53", new uint[] { box[0], box[1], box[2], box[3], box[0x53] });

		// the example of the standard: the key and the block 0123456789abcdef fedcba9876543210 give 681edf34 d206965e 86b3e94f 536e4246
		uint[] key = { 0x01234567, 0x89ABCDEF, 0xFEDCBA98, 0x76543210 };
		uint[] start = { 0xA3B1BAC6, 0x56AA3350, 0x677D9197, 0xB27022DC };
		uint[] constants = Each(32, i => (uint)((4 * i * 7 & 0xFF) << 24 | ((4 * i + 1) * 7 & 0xFF) << 16 | ((4 * i + 2) * 7 & 0xFF) << 8 | ((4 * i + 3) * 7 & 0xFF)));
		uint[] roundKeys = new uint[36];
		for (int i = 0; i < 4; i++) roundKeys[i] = key[i] ^ start[i];
		for (int i = 0; i < 32; i += 4) Array.Copy(PlainSm4(roundKeys, i, constants, i, box, expansion: true), 0, roundKeys, i + 4, 4);
		uint[] block = new uint[36];
		Array.Copy(key, block, 4);
		for (int i = 0; i < 32; i += 4) Array.Copy(PlainSm4(block, i, roundKeys, i + 4, box, expansion: false), 0, block, i + 4, 4);
		ExpectHex("the example of the standard", new[] { block[35], block[34], block[33], block[32] });

		uint[] values = Each(8, i => (uint)Next()), keys = Each(8, i => (uint)Next());
		uint[] expanded = ExpectHex("four round keys", Each(8, i => PlainSm4(values, i & 4, keys, i & 4, box, expansion: true)[i & 3]));
		uint[] rounds = ExpectHex("four rounds", Each(8, i => PlainSm4(values, i & 4, keys, i & 4, box, expansion: false)[i & 3]));

		if (Sm4.IsSupported)
		{
			Agree("Sm4.KeyExpansion 256", expanded, Elements(Sm4.KeyExpansion(Vector256.Create(values), Vector256.Create(keys))));
			Agree("Sm4.FourRounds 256", rounds, Elements(Sm4.FourRounds(Vector256.Create(values), Vector256.Create(keys))));
			Agree("Sm4.KeyExpansion 128", Part(expanded, 4, 4), Elements(Sm4.KeyExpansion(Vector128.Create(values, 4), Vector128.Create(keys, 4))));
			Agree("Sm4.FourRounds 128", Part(rounds, 4, 4), Elements(Sm4.FourRounds(Vector128.Create(values, 4), Vector128.Create(keys, 4))));

			// and the example with the instructions
			Vector128<uint> k = Vector128.Create(roundKeys, 0), state = Vector128.Create(key);
			for (int i = 0; i < 32; i += 4)
			{
				k = Sm4.KeyExpansion(k, Vector128.Create(constants, i));
				state = Sm4.FourRounds(state, k);
			}
			Agree("Sm4, the example of the standard", new[] { block[32], block[33], block[34], block[35] }, Elements(state));
		}
	}
}
