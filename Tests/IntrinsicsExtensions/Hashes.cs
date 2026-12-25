using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Extensions.Arm;

// Sha512 and Sm3: the instructions as plain code, as the documentation of the processor has them, each compared
// with its intrinsic, and for SHA-512 a whole hash three ways: by the definition of the hash, by the plain
// code of the four instructions used the way the instructions are meant to be used, and by the intrinsics.
// The first two are compared in every build, so the plain code of the instructions is checked without a
// processor that has them.
internal static partial class Program
{
	private static readonly ulong[] sha512Constants =
	{
		0x428A2F98D728AE22, 0x7137449123EF65CD, 0xB5C0FBCFEC4D3B2F, 0xE9B5DBA58189DBBC,
		0x3956C25BF348B538, 0x59F111F1B605D019, 0x923F82A4AF194F9B, 0xAB1C5ED5DA6D8118,
		0xD807AA98A3030242, 0x12835B0145706FBE, 0x243185BE4EE4B28C, 0x550C7DC3D5FFB4E2,
		0x72BE5D74F27B896F, 0x80DEB1FE3B1696B1, 0x9BDC06A725C71235, 0xC19BF174CF692694,
		0xE49B69C19EF14AD2, 0xEFBE4786384F25E3, 0x0FC19DC68B8CD5B5, 0x240CA1CC77AC9C65,
		0x2DE92C6F592B0275, 0x4A7484AA6EA6E483, 0x5CB0A9DCBD41FBD4, 0x76F988DA831153B5,
		0x983E5152EE66DFAB, 0xA831C66D2DB43210, 0xB00327C898FB213F, 0xBF597FC7BEEF0EE4,
		0xC6E00BF33DA88FC2, 0xD5A79147930AA725, 0x06CA6351E003826F, 0x142929670A0E6E70,
		0x27B70A8546D22FFC, 0x2E1B21385C26C926, 0x4D2C6DFC5AC42AED, 0x53380D139D95B3DF,
		0x650A73548BAF63DE, 0x766A0ABB3C77B2A8, 0x81C2C92E47EDAEE6, 0x92722C851482353B,
		0xA2BFE8A14CF10364, 0xA81A664BBC423001, 0xC24B8B70D0F89791, 0xC76C51A30654BE30,
		0xD192E819D6EF5218, 0xD69906245565A910, 0xF40E35855771202A, 0x106AA07032BBD1B8,
		0x19A4C116B8D2D0C8, 0x1E376C085141AB53, 0x2748774CDF8EEB99, 0x34B0BCB5E19B48A8,
		0x391C0CB3C5C95A63, 0x4ED8AA4AE3418ACB, 0x5B9CCA4F7763E373, 0x682E6FF3D6B2B8A3,
		0x748F82EE5DEFB2FC, 0x78A5636F43172F60, 0x84C87814A1F0AB72, 0x8CC702081A6439EC,
		0x90BEFFFA23631E28, 0xA4506CEBDE82BDE9, 0xBEF9A3F7B2C67915, 0xC67178F2E372532B,
		0xCA273ECEEA26619C, 0xD186B8C721C0C207, 0xEADA7DD6CDE0EB1E, 0xF57D4F7FEE6ED178,
		0x06F067AA72176FBA, 0x0A637DC5A2C898A6, 0x113F9804BEF90DAE, 0x1B710B35131C471B,
		0x28DB77F523047D84, 0x32CAAB7B40C72493, 0x3C9EBE0A15C9BEBC, 0x431D67C49C100D4C,
		0x4CC5D4BECB3E42B6, 0x597F299CFC657E2A, 0x5FCB6FAB3AD6FAEC, 0x6C44198C4A475817
	};

	private static readonly ulong[] sha512Start =
	{
		0x6A09E667F3BCC908, 0xBB67AE8584CAA73B, 0x3C6EF372FE94F82B, 0xA54FF53A5F1D36F1,
		0x510E527FADE682D1, 0x9B05688C2B3E6C1F, 0x1F83D9ABFB41BD6B, 0x5BE0CD19137E2179
	};

	private static ulong Ror(ulong value, int count) => (value >> count) | (value << (64 - count));
	private static uint Rol(uint value, int count) => (value << count) | (value >> (32 - count));

	private static ulong BigSigma0(ulong x) => Ror(x, 28) ^ Ror(x, 34) ^ Ror(x, 39);
	private static ulong BigSigma1(ulong x) => Ror(x, 14) ^ Ror(x, 18) ^ Ror(x, 41);
	private static ulong SmallSigma0(ulong x) => Ror(x, 1) ^ Ror(x, 8) ^ (x >> 7);
	private static ulong SmallSigma1(ulong x) => Ror(x, 19) ^ Ror(x, 61) ^ (x >> 6);

	// ---- the four instructions of SHA-512 as plain code; a vector is its two numbers, the lower one first ----

	/// <summary>SHA512H.</summary>
	private static ulong[] PlainHashUpdate1(ulong[] w, ulong[] x, ulong[] y)
	{
		ulong upper = ((y[1] & x[0]) ^ (~y[1] & x[1])) + BigSigma1(y[1]) + w[1];
		ulong sum = upper + y[0];
		ulong lower = ((sum & y[1]) ^ (~sum & x[0])) + BigSigma1(sum) + w[0];
		return new[] { lower, upper };
	}

	/// <summary>SHA512H2.</summary>
	private static ulong[] PlainHashUpdate2(ulong[] w, ulong[] x, ulong[] y)
	{
		ulong upper = ((x[0] & y[1]) ^ (x[0] & y[0]) ^ (y[1] & y[0])) + BigSigma0(y[0]) + w[1];
		ulong lower = ((upper & y[0]) ^ (upper & y[1]) ^ (y[1] & y[0])) + BigSigma0(upper) + w[0];
		return new[] { lower, upper };
	}

	/// <summary>SHA512SU0.</summary>
	private static ulong[] PlainScheduleUpdate0(ulong[] w, ulong[] x) => new[] { w[0] + SmallSigma0(w[1]), w[1] + SmallSigma0(x[0]) };

	/// <summary>SHA512SU1.</summary>
	private static ulong[] PlainScheduleUpdate1(ulong[] w, ulong[] x, ulong[] y) => new[] { w[0] + SmallSigma1(x[0]) + y[0], w[1] + SmallSigma1(x[1]) + y[1] };

	private static ulong[] Numbers(Vector128<ulong> vector) => new[] { vector.GetElement(0), vector.GetElement(1) };

	// each instruction by plain code or by its intrinsic
	private static ulong[] HashUpdate1(bool intrinsics, ulong[] w, ulong[] x, ulong[] y) => intrinsics ? Numbers(Sha512.HashUpdate1(Vector128.Create(w), Vector128.Create(x), Vector128.Create(y))) : PlainHashUpdate1(w, x, y);
	private static ulong[] HashUpdate2(bool intrinsics, ulong[] w, ulong[] x, ulong[] y) => intrinsics ? Numbers(Sha512.HashUpdate2(Vector128.Create(w), Vector128.Create(x), Vector128.Create(y))) : PlainHashUpdate2(w, x, y);
	private static ulong[] ScheduleUpdate0(bool intrinsics, ulong[] w, ulong[] x) => intrinsics ? Numbers(Sha512.ScheduleUpdate0(Vector128.Create(w), Vector128.Create(x))) : PlainScheduleUpdate0(w, x);
	private static ulong[] ScheduleUpdate1(bool intrinsics, ulong[] w, ulong[] x, ulong[] y) => intrinsics ? Numbers(Sha512.ScheduleUpdate1(Vector128.Create(w), Vector128.Create(x), Vector128.Create(y))) : PlainScheduleUpdate1(w, x, y);

	/// <summary>The one block of a message of up to 111 bytes, as 16 numbers.</summary>
	private static ulong[] Sha512Block(string message)
	{
		byte[] block = new byte[128];
		for (int i = 0; i < message.Length; i++) block[i] = (byte)message[i];
		block[message.Length] = 0x80;
		block[127] = (byte)(message.Length * 8);
		block[126] = (byte)(message.Length * 8 >> 8);
		return Each(16, i =>
		{
			ulong word = 0;
			for (int k = 0; k < 8; k++) word = (word << 8) | block[8 * i + k];
			return word;
		});
	}

	/// <summary>SHA-512 of one block, as the standard defines it.</summary>
	private static ulong[] Sha512ByDefinition(ulong[] block)
	{
		ulong[] w = new ulong[80];
		for (int i = 0; i < 80; i++) w[i] = i < 16 ? block[i] : SmallSigma1(w[i - 2]) + w[i - 7] + SmallSigma0(w[i - 15]) + w[i - 16];
		ulong a = sha512Start[0], b = sha512Start[1], c = sha512Start[2], d = sha512Start[3], e = sha512Start[4], f = sha512Start[5], g = sha512Start[6], h = sha512Start[7];
		for (int i = 0; i < 80; i++)
		{
			ulong t1 = h + BigSigma1(e) + ((e & f) ^ (~e & g)) + sha512Constants[i] + w[i];
			ulong t2 = BigSigma0(a) + ((a & b) ^ (a & c) ^ (b & c));
			h = g; g = f; f = e; e = d + t1; d = c; c = b; b = a; a = t1 + t2;
		}
		return new[] { sha512Start[0] + a, sha512Start[1] + b, sha512Start[2] + c, sha512Start[3] + d, sha512Start[4] + e, sha512Start[5] + f, sha512Start[6] + g, sha512Start[7] + h };
	}

	/// <summary>SHA-512 of one block with the four instructions: two rounds for each pair of words.</summary>
	private static ulong[] Sha512ByInstructions(ulong[] block, bool intrinsics)
	{
		ulong[][] words = Each(8, i => new[] { block[2 * i], block[2 * i + 1] });
		ulong[] ab = { sha512Start[0], sha512Start[1] }, cd = { sha512Start[2], sha512Start[3] }, ef = { sha512Start[4], sha512Start[5] }, gh = { sha512Start[6], sha512Start[7] };
		for (int pair = 0; pair < 40; pair++)
		{
			int at = pair % 8;
			if (pair >= 8)
			{
				ulong[] seven = words[(at + 4) % 8], ten = words[(at + 5) % 8];
				words[at] = ScheduleUpdate1(intrinsics, ScheduleUpdate0(intrinsics, words[at], words[(at + 1) % 8]), words[(at + 7) % 8], new[] { seven[1], ten[0] });
			}
			// the words with their constants, the two swapped, and h and g added
			ulong[] sum = { words[at][1] + sha512Constants[2 * pair + 1] + gh[0], words[at][0] + sha512Constants[2 * pair] + gh[1] };
			ulong[] half = HashUpdate1(intrinsics, sum, new[] { ef[1], gh[0] }, new[] { cd[1], ef[0] });
			ulong[] nextAb = HashUpdate2(intrinsics, half, cd, ab);
			ulong[] nextEf = { cd[0] + half[0], cd[1] + half[1] };
			gh = ef;
			ef = nextEf;
			cd = ab;
			ab = nextAb;
		}
		return new[] { sha512Start[0] + ab[0], sha512Start[1] + ab[1], sha512Start[2] + cd[0], sha512Start[3] + cd[1], sha512Start[4] + ef[0], sha512Start[5] + ef[1], sha512Start[6] + gh[0], sha512Start[7] + gh[1] };
	}

	private static bool Same(ulong[] left, ulong[] right)
	{
		for (int i = 0; i < left.Length; i++)
		{
			if (left[i] != right[i]) return false;
		}
		return true;
	}

	private static void TestSha512()
	{
		Console.WriteLine("---- SHA-512 ----");
		ulong[] w = { Next(), Next() }, x = { Next(), Next() }, y = { Next(), Next() };
		ulong[] update1 = ExpectHex("half of two rounds, e and f", PlainHashUpdate1(w, x, y));
		ulong[] update2 = ExpectHex("half of two rounds, a and b", PlainHashUpdate2(w, x, y));
		ulong[] schedule0 = ExpectHex("message schedule, first step", PlainScheduleUpdate0(w, x));
		ulong[] schedule1 = ExpectHex("message schedule, second step", PlainScheduleUpdate1(w, x, y));

		ulong[] abc = ExpectHex("SHA-512 of abc", Sha512ByDefinition(Sha512Block("abc")));
		Check("SHA-512 of abc is the hash of the standard", true, abc[0] == 0xddaf35a193617aba && abc[1] == 0xcc417349ae204131 && abc[7] == 0x2a9ac94fa54ca49f);
		Check("SHA-512 of abc by the plain code of the instructions", true, Same(abc, Sha512ByInstructions(Sha512Block("abc"), intrinsics: false)));
		string longer = "abcdefghbcdefghicdefghijdefghijkefghijklfghijklmghijklmnhijklmnoijklmnopjklmnopqklmnopqrlmnopqrsmnopqrstnopqrstu";
		ulong[] text = ExpectHex("SHA-512 of 111 letters", Sha512ByDefinition(Sha512Block(longer.Substring(0, 111))));
		Check("SHA-512 of 111 letters by the plain code of the instructions", true, Same(text, Sha512ByInstructions(Sha512Block(longer.Substring(0, 111)), intrinsics: false)));

		if (Sha512.IsSupported)
		{
			Vector128<ulong> wv = Vector128.Create(w), xv = Vector128.Create(x), yv = Vector128.Create(y);
			Check("Sha512.HashUpdate1", update1, Sha512.HashUpdate1(wv, xv, yv));
			Check("Sha512.HashUpdate2", update2, Sha512.HashUpdate2(wv, xv, yv));
			Check("Sha512.ScheduleUpdate0", schedule0, Sha512.ScheduleUpdate0(wv, xv));
			Check("Sha512.ScheduleUpdate1", schedule1, Sha512.ScheduleUpdate1(wv, xv, yv));
			Check("SHA-512 of abc by the intrinsics", true, Same(abc, Sha512ByInstructions(Sha512Block("abc"), intrinsics: true)));
			Check("SHA-512 of 111 letters by the intrinsics", true, Same(text, Sha512ByInstructions(Sha512Block(longer.Substring(0, 111)), intrinsics: true)));
		}
	}

	// ---- the instructions of SM3 as plain code; a vector is its four numbers, the lowest first ----

	/// <summary>SM3SS1.</summary>
	private static uint[] PlainSs1(uint[] a, uint[] b, uint[] c) => new uint[] { 0, 0, 0, Rol(Rol(a[3], 12) + b[3] + c[3], 7) };

	/// <summary>SM3TT1A and SM3TT1B.</summary>
	private static uint[] PlainTt1(uint[] a, uint[] b, uint[] c, int index, bool majority)
	{
		uint ss2 = b[3] ^ Rol(a[3], 12);
		uint mixed = majority ? (a[3] & a[1]) | (a[3] & a[2]) | (a[1] & a[2]) : a[1] ^ a[3] ^ a[2];
		return new[] { a[1], Rol(a[2], 9), a[3], mixed + a[0] + ss2 + c[index] };
	}

	/// <summary>SM3TT2A and SM3TT2B.</summary>
	private static uint[] PlainTt2(uint[] a, uint[] b, uint[] c, int index, bool choose)
	{
		uint mixed = choose ? (a[3] & a[2]) | (~a[3] & a[1]) : a[1] ^ a[3] ^ a[2];
		uint tt2 = mixed + a[0] + b[3] + c[index];
		return new[] { a[1], Rol(a[2], 19), a[3], tt2 ^ Rol(tt2, 9) ^ Rol(tt2, 17) };
	}

	/// <summary>SM3PARTW1.</summary>
	private static uint[] PlainPartW1(uint[] a, uint[] b, uint[] c)
	{
		uint[] result = { a[0] ^ b[0] ^ Rol(c[1], 15), a[1] ^ b[1] ^ Rol(c[2], 15), a[2] ^ b[2] ^ Rol(c[3], 15), 0 };
		for (int i = 0; i < 4; i++)
		{
			if (i == 3) result[3] = a[3] ^ b[3] ^ Rol(result[0], 15);
			result[i] = result[i] ^ Rol(result[i], 15) ^ Rol(result[i], 23);
		}
		return result;
	}

	/// <summary>SM3PARTW2.</summary>
	private static uint[] PlainPartW2(uint[] a, uint[] b, uint[] c)
	{
		uint[] turned = Each(4, i => b[i] ^ Rol(c[i], 7));
		uint[] result = Each(4, i => a[i] ^ turned[i]);
		uint last = Rol(turned[0], 15);
		result[3] ^= last ^ Rol(last, 15) ^ Rol(last, 23);
		return result;
	}

	private static void TestSm3()
	{
		Console.WriteLine("---- SM3 ----");
		uint[] a = Each(4, i => (uint)Next()), b = Each(4, i => (uint)Next()), c = Each(4, i => (uint)Next());
		uint[] ss1 = ExpectHex("SS1", PlainSs1(a, b, c));
		uint[][] tt1a = Each(4, i => ExpectHex("TT1 with exclusive or, word " + i.ToString(), PlainTt1(a, b, c, i, majority: false)));
		uint[][] tt1b = Each(4, i => ExpectHex("TT1 with majority, word " + i.ToString(), PlainTt1(a, b, c, i, majority: true)));
		uint[][] tt2a = Each(4, i => ExpectHex("TT2 with exclusive or, word " + i.ToString(), PlainTt2(a, b, c, i, choose: false)));
		uint[][] tt2b = Each(4, i => ExpectHex("TT2 with choice, word " + i.ToString(), PlainTt2(a, b, c, i, choose: true)));
		uint[] part1 = ExpectHex("message expansion, first step", PlainPartW1(a, b, c));
		uint[] part2 = ExpectHex("message expansion, second step", PlainPartW2(a, b, c));

		if (Sm3.IsSupported)
		{
			Vector128<uint> av = Vector128.Create(a), bv = Vector128.Create(b), cv = Vector128.Create(c);
			Check("Sm3.Ss1", ss1, Sm3.Ss1(av, bv, cv));
			Check("Sm3.Tt1A 0", tt1a[0], Sm3.Tt1A(av, bv, cv, 0));
			Check("Sm3.Tt1A 1", tt1a[1], Sm3.Tt1A(av, bv, cv, 1));
			Check("Sm3.Tt1A 2", tt1a[2], Sm3.Tt1A(av, bv, cv, 2));
			Check("Sm3.Tt1A 3", tt1a[3], Sm3.Tt1A(av, bv, cv, 3));
			Check("Sm3.Tt1B 0", tt1b[0], Sm3.Tt1B(av, bv, cv, 0));
			Check("Sm3.Tt1B 1", tt1b[1], Sm3.Tt1B(av, bv, cv, 1));
			Check("Sm3.Tt1B 2", tt1b[2], Sm3.Tt1B(av, bv, cv, 2));
			Check("Sm3.Tt1B 3", tt1b[3], Sm3.Tt1B(av, bv, cv, 3));
			Check("Sm3.Tt2A 0", tt2a[0], Sm3.Tt2A(av, bv, cv, 0));
			Check("Sm3.Tt2A 1", tt2a[1], Sm3.Tt2A(av, bv, cv, 1));
			Check("Sm3.Tt2A 2", tt2a[2], Sm3.Tt2A(av, bv, cv, 2));
			Check("Sm3.Tt2A 3", tt2a[3], Sm3.Tt2A(av, bv, cv, 3));
			Check("Sm3.Tt2B 0", tt2b[0], Sm3.Tt2B(av, bv, cv, 0));
			Check("Sm3.Tt2B 1", tt2b[1], Sm3.Tt2B(av, bv, cv, 1));
			Check("Sm3.Tt2B 2", tt2b[2], Sm3.Tt2B(av, bv, cv, 2));
			Check("Sm3.Tt2B 3", tt2b[3], Sm3.Tt2B(av, bv, cv, 3));
			Check("Sm3.ScheduleUpdate0", part1, Sm3.ScheduleUpdate0(av, bv, cv));
			Check("Sm3.ScheduleUpdate1", part2, Sm3.ScheduleUpdate1(av, bv, cv));
		}
	}
}
