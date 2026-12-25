using System;
using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Extensions.Arm;

// The options of SVE2 .NET has no class for: SveAes, SvePmull128 and SveBitperm. (SveI8mm and SveBf16 are
// tested with I8mm and Bf16, whose plain code they share.)
internal static partial class Program
{
	// ---- SveAes: the steps of a round of AES ----

	private static byte TimesTwo(byte value) => (byte)(value << 1 ^ ((value & 0x80) != 0 ? 0x1B : 0));

	private static byte Times(byte left, byte right)
	{
		byte product = 0;
		for (int bit = 0; bit < 8; bit++, left = TimesTwo(left))
		{
			if ((right >> bit & 1) != 0) product ^= left;
		}
		return product;
	}

	/// <summary>The substitution of AES: the inverse of the byte in the field of AES, and then the bits mixed.</summary>
	private static byte Substituted(byte value)
	{
		byte inverse = 0;
		for (int candidate = 1; candidate < 256 && value != 0; candidate++)
		{
			if (Times(value, (byte)candidate) == 1) { inverse = (byte)candidate; break; }
		}
		int mixed = inverse;
		for (int turn = 1; turn <= 4; turn++) mixed ^= (inverse << turn | inverse >> 8 - turn) & 0xFF;
		return (byte)(mixed ^ 0x63);
	}

	private static byte[] Encrypted(byte[] value, byte[] key, byte[] box)
	{
		// the key is added, the rows are shifted (row r by r columns), the bytes are substituted
		return Each(16, i => box[value[(i + 4 * (i % 4)) % 16] ^ key[(i + 4 * (i % 4)) % 16]]);
	}

	private static byte[] Decrypted(byte[] value, byte[] key, byte[] boxBack)
	{
		return Each(16, i => boxBack[value[(i + 12 * (i % 4)) % 16] ^ key[(i + 12 * (i % 4)) % 16]]);
	}

	private static byte[] Mixed(byte[] value, byte a, byte b, byte c, byte d)
	{
		return Each(16, i =>
		{
			int column = i & ~3, row = i & 3;
			return (byte)(Times(value[column + row], a) ^ Times(value[column + (row + 1) % 4], b) ^ Times(value[column + (row + 2) % 4], c) ^ Times(value[column + (row + 3) % 4], d));
		});
	}

	private static ulong[] Halves(byte[] bytes) => Each(2, half =>
	{
		ulong number = 0;
		for (int i = 7; i >= 0; i--) number = number << 8 | bytes[8 * half + i];
		return number;
	});

	private static void TestSveAes()
	{
		Console.WriteLine("---- AES on SVE registers ----");
		byte[] box = Each(256, i => Substituted((byte)i));
		byte[] boxBack = new byte[256];
		for (int i = 0; i < 256; i++) boxBack[box[i]] = (byte)i;
		// the table of the standard begins 63 7c 77 7b, and the byte 53 becomes ed
		ExpectHex("substitution of 00, 01, 02, 03 and 53", new uint[] { box[0], box[1], box[2], box[3], box[0x53] });

		byte[] value = Each(16, i => (byte)Next());
		byte[] key = Each(16, i => (byte)Next());
		byte[] encrypted = Encrypted(value, key, box);
		byte[] decrypted = Decrypted(value, key, boxBack);
		byte[] mixed = Mixed(value, 2, 3, 1, 1);
		byte[] mixedBack = Mixed(value, 14, 11, 13, 9);
		ExpectHex("value", Halves(value));
		ExpectHex("round of encryption", Halves(encrypted));
		ExpectHex("round of decryption", Halves(decrypted));
		ExpectHex("columns mixed", Halves(mixed));
		ExpectHex("columns mixed back", Halves(mixedBack));
		// a round and its way back, in plain code: decrypting what was encrypted with no key gives the value
		ExpectHex("encrypted and decrypted", Halves(Decrypted(Encrypted(value, new byte[16], box), new byte[16], boxBack)));
		ExpectHex("mixed and mixed back", Halves(Mixed(mixed, 14, 11, 13, 9)));

		if (SveAes.IsSupported)
		{
			Vector<byte> v = Vector128.Create(value).AsVector(), k = Vector128.Create(key).AsVector();
			Check("SveAes.Encrypt", encrypted, SveAes.Encrypt(v, k).AsVector128());
			Check("SveAes.Decrypt", decrypted, SveAes.Decrypt(v, k).AsVector128());
			Check("SveAes.MixColumns", mixed, SveAes.MixColumns(v).AsVector128());
			Check("SveAes.InverseMixColumns", mixedBack, SveAes.InverseMixColumns(v).AsVector128());
		}
	}

	// ---- SvePmull128: the product of two polynomials of 64 bits ----

	private static ulong[] PolynomialProduct(ulong left, ulong right)
	{
		ulong low = 0, high = 0;
		for (int bit = 0; bit < 64; bit++)
		{
			if ((right >> bit & 1) == 0) continue;
			low ^= left << bit;
			if (bit != 0) high ^= left >> 64 - bit;
		}
		return new[] { low, high };
	}

	private static void TestSvePmull128()
	{
		Console.WriteLine("---- products of polynomials of 64 bits on SVE registers ----");
		ulong[][] lefts = { new[] { Next(), Next() }, new[] { ulong.MaxValue, 0x8000000000000000ul }, new[] { 1ul, 0ul } };
		ulong[][] rights = { new[] { Next(), Next() }, new[] { ulong.MaxValue, 0x8000000000000001ul }, new[] { Next(), Next() } };
		for (int i = 0; i < lefts.Length; i++)
		{
			ulong[] even = ExpectHex("product of the lower numbers", PolynomialProduct(lefts[i][0], rights[i][0]));
			ulong[] odd = ExpectHex("product of the upper numbers", PolynomialProduct(lefts[i][1], rights[i][1]));
			if (SvePmull128.IsSupported)
			{
				Vector<ulong> l = Vector128.Create(lefts[i]).AsVector(), r = Vector128.Create(rights[i]).AsVector();
				Check("SvePmull128.PolynomialMultiplyWideningEven", even, SvePmull128.PolynomialMultiplyWideningEven(l, r).AsVector128());
				Check("SvePmull128.PolynomialMultiplyWideningOdd", odd, SvePmull128.PolynomialMultiplyWideningOdd(l, r).AsVector128());
			}
		}
	}

	// ---- SveBitperm: the bits of a number moved by a mask ----

	private static ulong Extracted(ulong value, ulong mask, int bits)
	{
		ulong result = 0;
		for (int bit = 0, next = 0; bit < bits; bit++)
		{
			if ((mask >> bit & 1) != 0) result |= (value >> bit & 1) << next++;
		}
		return result;
	}

	private static ulong Deposited(ulong value, ulong mask, int bits)
	{
		ulong result = 0;
		for (int bit = 0, next = 0; bit < bits; bit++)
		{
			if ((mask >> bit & 1) != 0) result |= (value >> next++ & 1) << bit;
		}
		return result;
	}

	private static ulong Grouped(ulong value, ulong mask, int bits)
	{
		int count = 0;
		for (int bit = 0; bit < bits; bit++) count += (int)(mask >> bit & 1);
		ulong others = Extracted(value, ~mask, bits);
		return Extracted(value, mask, bits) | (count == 64 ? 0 : others << count);
	}

	private static void TestSveBitperm()
	{
		Console.WriteLine("---- bit permutations on SVE registers ----");
		// masks of every kind: random ones, none of the bits, all of them, one bit
		ulong[] values = Each(16, i => Next());
		ulong[] masks = Each(16, i => i == 1 ? 0ul : i == 2 ? ulong.MaxValue : i == 3 ? 0x8000000000000000ul : i == 4 ? 0x8080808080808080ul : i == 5 ? 0x0101010101010101ul : Next());

		byte[] v8 = Each(16, i => (byte)values[i]), m8 = Each(16, i => (byte)masks[i]);
		ushort[] v16 = Each(8, i => (ushort)values[i]), m16 = Each(8, i => (ushort)masks[i]);
		uint[] v32 = Each(4, i => (uint)values[i]), m32 = Each(4, i => (uint)masks[i]);

		byte[] deposit8 = Each(16, i => (byte)Deposited(v8[i], m8[i], 8)), extract8 = Each(16, i => (byte)Extracted(v8[i], m8[i], 8)), group8 = Each(16, i => (byte)Grouped(v8[i], m8[i], 8));
		ushort[] deposit16 = Each(8, i => (ushort)Deposited(v16[i], m16[i], 16)), extract16 = Each(8, i => (ushort)Extracted(v16[i], m16[i], 16)), group16 = Each(8, i => (ushort)Grouped(v16[i], m16[i], 16));
		uint[] deposit32 = Each(4, i => (uint)Deposited(v32[i], m32[i], 32)), extract32 = Each(4, i => (uint)Extracted(v32[i], m32[i], 32)), group32 = Each(4, i => (uint)Grouped(v32[i], m32[i], 32));
		ExpectHex("bytes deposited", Halves(deposit8));
		ExpectHex("bytes extracted", Halves(extract8));
		ExpectHex("bytes grouped", Halves(group8));
		ExpectHex("numbers of 16 bits deposited", deposit16);
		ExpectHex("numbers of 16 bits extracted", extract16);
		ExpectHex("numbers of 16 bits grouped", group16);
		ExpectHex("numbers of 32 bits deposited", deposit32);
		ExpectHex("numbers of 32 bits extracted", extract32);
		ExpectHex("numbers of 32 bits grouped", group32);
		if (SveBitperm.IsSupported)
		{
			Check("SveBitperm.BitDeposit 8", deposit8, SveBitperm.BitDeposit(Vector128.Create(v8).AsVector(), Vector128.Create(m8).AsVector()).AsVector128());
			Check("SveBitperm.BitExtract 8", extract8, SveBitperm.BitExtract(Vector128.Create(v8).AsVector(), Vector128.Create(m8).AsVector()).AsVector128());
			Check("SveBitperm.BitGroup 8", group8, SveBitperm.BitGroup(Vector128.Create(v8).AsVector(), Vector128.Create(m8).AsVector()).AsVector128());
			Check("SveBitperm.BitDeposit 16", deposit16, SveBitperm.BitDeposit(Vector128.Create(v16).AsVector(), Vector128.Create(m16).AsVector()).AsVector128());
			Check("SveBitperm.BitExtract 16", extract16, SveBitperm.BitExtract(Vector128.Create(v16).AsVector(), Vector128.Create(m16).AsVector()).AsVector128());
			Check("SveBitperm.BitGroup 16", group16, SveBitperm.BitGroup(Vector128.Create(v16).AsVector(), Vector128.Create(m16).AsVector()).AsVector128());
			Check("SveBitperm.BitDeposit 32", deposit32, SveBitperm.BitDeposit(Vector128.Create(v32).AsVector(), Vector128.Create(m32).AsVector()).AsVector128());
			Check("SveBitperm.BitExtract 32", extract32, SveBitperm.BitExtract(Vector128.Create(v32).AsVector(), Vector128.Create(m32).AsVector()).AsVector128());
			Check("SveBitperm.BitGroup 32", group32, SveBitperm.BitGroup(Vector128.Create(v32).AsVector(), Vector128.Create(m32).AsVector()).AsVector128());
		}

		for (int at = 0; at < 16; at += 2)
		{
			ulong[] v64 = Part(values, at, 2), m64 = Part(masks, at, 2);
			ulong[] deposit = ExpectHex("numbers of 64 bits deposited", Each(2, i => Deposited(v64[i], m64[i], 64)));
			ulong[] extract = ExpectHex("numbers of 64 bits extracted", Each(2, i => Extracted(v64[i], m64[i], 64)));
			ulong[] group = ExpectHex("numbers of 64 bits grouped", Each(2, i => Grouped(v64[i], m64[i], 64)));
			if (SveBitperm.IsSupported)
			{
				Vector<ulong> v = Vector128.Create(v64).AsVector(), m = Vector128.Create(m64).AsVector();
				Check("SveBitperm.BitDeposit 64", deposit, SveBitperm.BitDeposit(v, m).AsVector128());
				Check("SveBitperm.BitExtract 64", extract, SveBitperm.BitExtract(v, m).AsVector128());
				Check("SveBitperm.BitGroup 64", group, SveBitperm.BitGroup(v, m).AsVector128());
			}
		}
	}
}
