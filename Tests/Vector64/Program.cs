using System;
using System.Runtime.Intrinsics;

// Vector64<T>, a vector of 64 bits: the type, its conversions to and from Vector128<T>, and its operations.
// IL2X runs it as plain code in every SIMD level, so the output is the same everywhere and the same as on .NET:
// ExpectedOutput.txt is what this file prints when it runs on .NET itself.
internal static unsafe class Program
{
	private static int failures;

	private static void Check(string name, bool condition)
	{
		if (condition) return;
		failures++;
		Console.WriteLine("FAILED: " + name);
	}

	private static string Thrown(Action action)
	{
		try
		{
			action();
			return "nothing";
		}
		catch (Exception exception)
		{
			return exception.GetType().Name;
		}
	}

	private static int Main()
	{
		TheType();
		Creation();
		Elements();
		Halves();
		Memory();
		Arithmetic();
		MinimumAndMaximum();
		Bits();
		Comparison();
		RoundingAndConversion();
		Shuffles();

		Console.WriteLine(failures == 0 ? "ok" : "failures: " + failures);
		return failures;
	}

	private static void TheType()
	{
		Console.WriteLine("---- the type ----");
		Console.WriteLine("Count: " + Vector64<sbyte>.Count + " " + Vector64<byte>.Count + " " + Vector64<short>.Count + " " + Vector64<ushort>.Count + " "
			+ Vector64<int>.Count + " " + Vector64<uint>.Count + " " + Vector64<long>.Count + " " + Vector64<ulong>.Count + " "
			+ Vector64<float>.Count + " " + Vector64<double>.Count);
		Console.WriteLine("IsSupported: " + Vector64<int>.IsSupported + " " + Vector64<double>.IsSupported + " " + Vector64<char>.IsSupported + " " + Vector64<bool>.IsSupported + " " + Vector64<decimal>.IsSupported);
		Console.WriteLine("size: " + sizeof(Vector64<byte>) + " " + sizeof(Vector64<double>));
		Console.WriteLine("Count of char: " + Thrown(() => Console.WriteLine(Vector64<char>.Count)));

		Console.WriteLine("Zero: " + Vector64<int>.Zero + " " + Vector64<float>.Zero + " " + Vector64<byte>.Zero);
		Console.WriteLine("One: " + Vector64<sbyte>.One + " " + Vector64<ushort>.One + " " + Vector64<long>.One + " " + Vector64<float>.One + " " + Vector64<double>.One);
		Console.WriteLine("AllBitsSet: " + Vector64<byte>.AllBitsSet + " " + Vector64<short>.AllBitsSet + " " + Vector64<uint>.AllBitsSet + " " + Vector64<long>.AllBitsSet + " " + Vector64<ulong>.AllBitsSet);
		Console.WriteLine("AllBitsSet as bits: " + Vector64<float>.AllBitsSet.AsUInt32() + " " + Vector64<double>.AllBitsSet.AsUInt64());
		Console.WriteLine("Indices: " + Vector64<byte>.Indices + " " + Vector64<short>.Indices + " " + Vector64<int>.Indices + " " + Vector64<float>.Indices + " " + Vector64<double>.Indices);

		Vector64<int> a = Vector64.Create(3, -4);
		Vector64<int> b = Vector64.Create(3, -4);
		Vector64<int> c = Vector64.Create(3, 4);
		Console.WriteLine("Equals: " + a.Equals(b) + " " + a.Equals(c) + " " + a.Equals((object)b) + " " + a.Equals((object)c) + " " + a.Equals("text") + " " + a.Equals(null));
		Console.WriteLine("Equals of NaN: " + Vector64.Create(float.NaN, 1f).Equals(Vector64.Create(float.NaN, 1f)) + " " + Vector64.Create(double.NaN).Equals(Vector64.Create(double.NaN)));
		Console.WriteLine("Equals of zeros: " + Vector64.Create(0f, -0f).Equals(Vector64.Create(-0f, 0f)));
		Check("hash codes of equal vectors", a.GetHashCode() == b.GetHashCode());
		Check("hash code is stable", a.GetHashCode() == a.GetHashCode());
		Console.WriteLine("ToString: " + Vector64.Create((sbyte)-1, 2, -3, 4, -5, 6, -7, 8) + " " + Vector64.Create(1.5f, -2.25f) + " " + Vector64.Create(-0.5) + " " + Vector64.Create(ulong.MaxValue));

		object boxed = a;
		Console.WriteLine("boxed: " + boxed + " " + (boxed is Vector64<int>) + " " + (boxed is Vector64<uint>) + " " + ((Vector64<int>)boxed).Equals(a));
		IEquatable<Vector64<int>> equatable = a;
		Console.WriteLine("IEquatable: " + equatable.Equals(b) + " " + equatable.Equals(c));
	}

	private static void Creation()
	{
		Console.WriteLine("---- creation ----");
		Console.WriteLine(Vector64.Create((sbyte)-7) + " " + Vector64.Create((byte)200) + " " + Vector64.Create((short)-300) + " " + Vector64.Create((ushort)60000));
		Console.WriteLine(Vector64.Create(-70000) + " " + Vector64.Create(4000000000u) + " " + Vector64.Create(-5000000000L) + " " + Vector64.Create(18000000000000000000ul));
		Console.WriteLine(Vector64.Create(1.25f) + " " + Vector64.Create(-2.5));
		Console.WriteLine(Vector64.Create<short>(5) + " " + Vector64.Create<double>(0.125));

		Console.WriteLine(Vector64.Create((sbyte)1, -2, 3, -4, 5, -6, 7, -8) + " " + Vector64.Create((byte)1, 2, 3, 4, 5, 6, 7, 255));
		Console.WriteLine(Vector64.Create((short)1, -2, 3, -4) + " " + Vector64.Create((ushort)1, 2, 3, 65535));
		Console.WriteLine(Vector64.Create(1, -2) + " " + Vector64.Create(1u, 4294967295u) + " " + Vector64.Create(1.5f, -2.5f));

		Console.WriteLine("scalar: " + Vector64.CreateScalar((byte)9) + " " + Vector64.CreateScalar(-9) + " " + Vector64.CreateScalar(2.5f) + " " + Vector64.CreateScalar(9L) + " " + Vector64.CreateScalar(-1.5));
		Console.WriteLine("scalar unsafe, first element: " + Vector64.CreateScalarUnsafe((short)-9).ToScalar() + " " + Vector64.CreateScalarUnsafe(7.5f).ToScalar());
		Console.WriteLine("sequence: " + Vector64.CreateSequence((byte)250, (byte)3) + " " + Vector64.CreateSequence((short)-10, (short)7) + " " + Vector64.CreateSequence(100, -1000) + " "
			+ Vector64.CreateSequence(0.5f, 0.25f) + " " + Vector64.CreateSequence(5L, 3L) + " " + Vector64.CreateSequence(1.5, 2.0));

		int[] ints = { 10, 20, 30, 40, 50 };
		Console.WriteLine("array: " + Vector64.Create(ints) + " " + Vector64.Create(ints, 3) + " " + Vector64.Create(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 1) + " " + Vector64.Create(new double[] { 1.5 }));
		Console.WriteLine("array too short: " + Thrown(() => Vector64.Create(new int[1])) + ", " + Thrown(() => Vector64.Create(ints, 4)) + ", " + Thrown(() => Vector64.Create(ints, -1)) + ", " + Thrown(() => Vector64.Create(ints, 6)));
		Console.WriteLine("no array: " + Thrown(() => Vector64.Create((int[])null!)));
		Console.WriteLine("span: " + Vector64.Create(new ReadOnlySpan<int>(ints, 1, 3)) + " " + Vector64.Create(new ReadOnlySpan<float>(new[] { 1.5f, 2.5f })));
		Console.WriteLine("span too short: " + Thrown(() => Vector64.Create(new ReadOnlySpan<int>(ints, 4, 1))) + ", " + Thrown(() => Vector64.Create(ReadOnlySpan<long>.Empty)));
	}

	private static void Elements()
	{
		Console.WriteLine("---- elements ----");
		Vector64<short> shorts = Vector64.Create((short)10, -20, 30, -40);
		Console.WriteLine("GetElement: " + shorts.GetElement(0) + " " + shorts.GetElement(1) + " " + shorts.GetElement(2) + " " + shorts.GetElement(3));
		Console.WriteLine("indexer: " + shorts[0] + " " + shorts[3] + " " + Vector64.Create(1.5f, 2.5f)[1] + " " + Vector64.Create(7.5)[0]);
		Console.WriteLine("out of range: " + Thrown(() => shorts.GetElement(4)) + ", " + Thrown(() => shorts.GetElement(-1)) + ", " + Thrown(() => Console.WriteLine(shorts[4])) + ", " + Thrown(() => Vector64.Create(1L).GetElement(1)));
		Console.WriteLine("WithElement: " + shorts.WithElement(0, (short)1) + " " + shorts.WithElement(3, (short)4) + " " + Vector64.Create(1.5f).WithElement(1, -1f) + " " + Vector64.Create(5ul).WithElement(0, 6ul));
		Console.WriteLine("the vector stays: " + shorts);
		Console.WriteLine("WithElement out of range: " + Thrown(() => shorts.WithElement(4, (short)0)) + ", " + Thrown(() => Vector64.Create(1.0).WithElement(1, 2.0)));
		Console.WriteLine("ToScalar: " + shorts.ToScalar() + " " + Vector64.Create(2.5f, 3.5f).ToScalar() + " " + Vector64.Create(-8L).ToScalar() + " " + Vector64.Create((byte)1, 2, 3, 4, 5, 6, 7, 8).ToScalar());

		Console.WriteLine("---- the same bits ----");
		Vector64<byte> bytes = Vector64.Create((byte)0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x88);
		Console.WriteLine(bytes.AsSByte() + " " + bytes.AsByte());
		Console.WriteLine(bytes.AsInt16() + " " + bytes.AsUInt16());
		Console.WriteLine(bytes.AsInt32() + " " + bytes.AsUInt32());
		Console.WriteLine(bytes.AsInt64() + " " + bytes.AsUInt64());
		Console.WriteLine(Vector64.Create(0x3FC00000, unchecked((int)0xC0200000)).AsSingle() + " " + Vector64.Create(0x3FF8000000000000L).AsDouble());
		Console.WriteLine(Vector64.Create(1.5f, -2.5f).AsUInt32() + " " + Vector64.Create(1.5).AsInt64() + " " + Vector64.Create(1.5).AsByte());
		Console.WriteLine(Vector64.Create(1.5f, -2.5f).As<float, ushort>() + " " + Vector64.Create(-1L).As<long, float>().AsInt32() + " " + bytes.As<byte, ulong>().As<ulong, byte>());
	}

	private static void Halves()
	{
		Console.WriteLine("---- with Vector128 ----");
		Vector64<int> lower = Vector64.Create(1, 2);
		Vector64<int> upper = Vector64.Create(3, 4);
		Vector128<int> whole = Vector128.Create(lower, upper);
		Console.WriteLine("Create: " + whole + " " + Vector128.Create(Vector64.Create(1.5), Vector64.Create(-2.5)) + " " + Vector128.Create(Vector64.Create((byte)1, 2, 3, 4, 5, 6, 7, 8), Vector64.Create((byte)9)));
		Console.WriteLine("Create of one: " + Vector128.Create(lower) + " " + Vector128.Create(Vector64.Create(1.5f, 2.5f)) + " " + Vector128.Create(Vector64.Create(7L)));
		Console.WriteLine("GetLower: " + whole.GetLower() + " " + Vector128.Create(1.5f, 2.5f, 3.5f, 4.5f).GetLower() + " " + Vector128.Create(5L, 6L).GetLower() + " " + Vector128.Create((short)1, 2, 3, 4, 5, 6, 7, 8).GetLower());
		Console.WriteLine("GetUpper: " + whole.GetUpper() + " " + Vector128.Create(1.5f, 2.5f, 3.5f, 4.5f).GetUpper() + " " + Vector128.Create(5L, 6L).GetUpper() + " " + Vector128.Create((short)1, 2, 3, 4, 5, 6, 7, 8).GetUpper());
		Console.WriteLine("WithLower: " + whole.WithLower(Vector64.Create(-1, -2)) + " " + Vector128.Create(1.5, 2.5).WithLower(Vector64.Create(9.5)));
		Console.WriteLine("WithUpper: " + whole.WithUpper(Vector64.Create(-3, -4)) + " " + Vector128.Create(1.5, 2.5).WithUpper(Vector64.Create(9.5)));
		Console.WriteLine("the vector stays: " + whole);
		Console.WriteLine("ToVector128: " + lower.ToVector128() + " " + Vector64.Create(1.5f, 2.5f).ToVector128() + " " + Vector64.Create(-1L).ToVector128() + " " + Vector64.Create((ushort)1, 2, 3, 4).ToVector128());
		Console.WriteLine("ToVector128Unsafe, lower half: " + upper.ToVector128Unsafe().GetLower() + " " + Vector64.Create(2.5).ToVector128Unsafe().ToScalar());
		Console.WriteLine("and back: " + lower.ToVector128().GetLower() + " " + Vector128.Create(whole.GetUpper(), whole.GetLower()));

		// what the 128 bit operations make of halves put together
		Console.WriteLine("sum of the whole: " + Vector128.Sum(Vector128.Create(lower, upper)) + " " + Vector128.Sum(Vector128.Create(Vector64.Create(1.5f, 2.5f), Vector64.Create(3.5f, 4.5f))));
		Console.WriteLine("halves of a sum: " + (whole + whole).GetLower() + " " + (whole * whole).GetUpper());
	}

	private static void Memory()
	{
		Console.WriteLine("---- memory ----");
		short* values = stackalloc short[] { 1, -2, 3, -4, 5, -6, 7, -8 };
		Console.WriteLine("Load: " + Vector64.Load(values) + " " + Vector64.Load(values + 3) + " " + Vector64.LoadAligned(values + 4));
		short[] array = { 10, 20, 30, 40, 50, 60 };
		Console.WriteLine("LoadUnsafe: " + Vector64.LoadUnsafe(ref array[0]) + " " + Vector64.LoadUnsafe(ref array[0], 2) + " " + Vector64.LoadUnsafe(in array[1]));

		short* target = stackalloc short[6];
		for (int i = 0; i < 6; i++) target[i] = 99;
		Vector64.Create((short)1, 2, 3, 4).Store(target + 1);
		Console.WriteLine("Store: " + target[0] + " " + target[1] + " " + target[2] + " " + target[3] + " " + target[4] + " " + target[5]);
		Vector64.Create((short)5, 6, 7, 8).StoreAligned(target);
		Console.WriteLine("StoreAligned: " + target[0] + " " + target[1] + " " + target[2] + " " + target[3] + " " + target[4] + " " + target[5]);

		float[] floats = new float[5];
		Vector64.Create(1.5f, 2.5f).StoreUnsafe(ref floats[0]);
		Vector64.Create(3.5f, 4.5f).StoreUnsafe(ref floats[1], 2);
		Console.WriteLine("StoreUnsafe: " + string.Join(" ", floats));

		int[] ints = new int[4];
		Vector64.Create(7, 8).CopyTo(ints);
		Vector64.Create(9, 10).CopyTo(ints, 2);
		Console.WriteLine("CopyTo: " + string.Join(" ", ints));
		Console.WriteLine("CopyTo too short: " + Thrown(() => Vector64.Create(1, 2).CopyTo(new int[1])) + ", " + Thrown(() => Vector64.Create(1, 2).CopyTo(ints, 3)) + ", " + Thrown(() => Vector64.Create(1, 2).CopyTo(ints, 4)) + ", " + Thrown(() => Vector64.Create(1, 2).CopyTo(ints, -1)));
		Console.WriteLine("CopyTo no array: " + Thrown(() => Vector64.Create(1, 2).CopyTo((int[])null!)));

		Span<long> longs = new long[2];
		Vector64.Create(-5L).CopyTo(longs);
		Console.WriteLine("CopyTo a span: " + longs[0] + " " + longs[1] + ", too short: " + Thrown(() => Vector64.Create(1, 2).CopyTo(new Span<int>(new int[1]))));
		Console.WriteLine("TryCopyTo: " + Vector64.Create(6L).TryCopyTo(longs.Slice(1)) + " " + longs[0] + " " + longs[1] + " " + Vector64.Create(1, 2).TryCopyTo(new Span<int>(new int[1])) + " " + Vector64.Create(7L).TryCopyTo(Span<long>.Empty));
	}

	private static void Arithmetic()
	{
		Console.WriteLine("---- arithmetic ----");
		Vector64<int> a = Vector64.Create(7, -3);
		Vector64<int> b = Vector64.Create(2, 5);
		Console.WriteLine("int: " + (a + b) + " " + (a - b) + " " + (a * b) + " " + (a / b) + " " + (-a) + " " + (+a));
		Console.WriteLine("int with a number: " + (a * 3) + " " + (3 * a) + " " + (a / 2));
		Console.WriteLine("methods: " + Vector64.Add(a, b) + " " + Vector64.Subtract(a, b) + " " + Vector64.Multiply(a, b) + " " + Vector64.Multiply(a, 3) + " " + Vector64.Multiply(3, a) + " " + Vector64.Divide(a, b) + " " + Vector64.Divide(a, 2) + " " + Vector64.Negate(a));
		Console.WriteLine("int wraps: " + (Vector64.Create(int.MaxValue, int.MinValue) + Vector64.Create(1, -1)) + " " + (Vector64.Create(int.MaxValue) * 2) + " " + (-Vector64.Create(int.MinValue)));

		Vector64<byte> bytes = Vector64.Create((byte)1, 2, 3, 4, 250, 251, 252, 253);
		Console.WriteLine("byte: " + (bytes + Vector64.Create((byte)5)) + " " + (bytes - Vector64.Create((byte)3)) + " " + (bytes * Vector64.Create((byte)2)) + " " + (bytes / Vector64.Create((byte)3)) + " " + (-bytes));
		Vector64<sbyte> sbytes = Vector64.Create((sbyte)1, -2, 3, -4, 125, -126, 127, -128);
		Console.WriteLine("sbyte: " + (sbytes + Vector64.Create((sbyte)5)) + " " + (sbytes * Vector64.Create((sbyte)3)) + " " + (-sbytes));
		Vector64<short> shorts = Vector64.Create((short)1000, -2000, 30000, -32768);
		Console.WriteLine("short: " + (shorts + shorts) + " " + (shorts * shorts) + " " + (shorts / Vector64.Create((short)7)));
		Console.WriteLine("ushort and uint: " + (Vector64.Create((ushort)1, 2, 3, 65535) - Vector64.Create((ushort)2)) + " " + (Vector64.Create(1u, 4000000000u) * 3u) + " " + (-Vector64.Create(1u, 2u)));
		Console.WriteLine("long and ulong: " + (Vector64.Create(long.MaxValue) + Vector64.Create(1L)) + " " + (Vector64.Create(-9L) / 2) + " " + (Vector64.Create(ulong.MaxValue) * 2ul) + " " + (Vector64.Create(7ul) - Vector64.Create(9ul)));

		Vector64<float> floats = Vector64.Create(1.5f, -2.25f);
		Console.WriteLine("float: " + (floats + floats) + " " + (floats - Vector64.Create(0.5f)) + " " + (floats * floats) + " " + (floats / Vector64.Create(4f)) + " " + (-floats) + " " + (floats * 2f) + " " + (floats / 0f).AsUInt32());
		Console.WriteLine("double: " + (Vector64.Create(1.5) + Vector64.Create(0.25)) + " " + (Vector64.Create(1.5) * Vector64.Create(-3.0)) + " " + (Vector64.Create(1.0) / Vector64.Create(3.0)) + " " + (-Vector64.Create(0.0)).AsInt64());

		Console.WriteLine("Abs: " + Vector64.Abs(a) + " " + Vector64.Abs(sbytes) + " " + Vector64.Abs(shorts) + " " + Vector64.Abs(bytes) + " " + Vector64.Abs(floats) + " " + Vector64.Abs(Vector64.Create(-0.0)).AsInt64() + " " + Vector64.Abs(Vector64.Create(long.MinValue)));
		Console.WriteLine("Sqrt: " + Vector64.Sqrt(Vector64.Create(16f, 2.25f)) + " " + Vector64.Sqrt(Vector64.Create(6.25)) + " " + Vector64.Sqrt(Vector64.Create(17, 100)) + " " + Vector64.Sqrt(Vector64.Create(-1f)));
		Console.WriteLine("Sum: " + Vector64.Sum(a) + " " + Vector64.Sum(bytes) + " " + Vector64.Sum(sbytes) + " " + Vector64.Sum(shorts) + " " + Vector64.Sum(Vector64.Create(int.MaxValue, 1)) + " "
			+ Vector64.Sum(Vector64.Create(-7L)) + " " + Vector64.Sum(Vector64.Create(7ul)) + " " + Vector64.Sum(floats) + " " + Vector64.Sum(Vector64.Create(2.5)));
		Console.WriteLine("Dot: " + Vector64.Dot(a, b) + " " + Vector64.Dot(bytes, bytes) + " " + Vector64.Dot(floats, Vector64.Create(2f, 4f)) + " " + Vector64.Dot(Vector64.Create(1.5), Vector64.Create(-4.0)) + " " + Vector64.Dot(Vector64.Create(3L), Vector64.Create(-5L)));
		Console.WriteLine("divide by zero: " + Thrown(() => Console.WriteLine(a / Vector64.Create(1, 0))) + ", " + Thrown(() => Console.WriteLine(Vector64.Create(5L) / 0L)));
	}

	private static void MinimumAndMaximum()
	{
		Console.WriteLine("---- minimum and maximum ----");
		Vector64<int> a = Vector64.Create(7, -3);
		Vector64<int> b = Vector64.Create(2, 5);
		Console.WriteLine("int: " + Vector64.Min(a, b) + " " + Vector64.Max(a, b));
		Console.WriteLine("bytes: " + Vector64.Min(Vector64.Create((byte)1, 200, 3, 255, 0, 6, 7, 8), Vector64.Create((byte)100)) + " " + Vector64.Max(Vector64.Create((sbyte)1, -100, 3, 127, 0, -128, 7, 8), Vector64.Create((sbyte)-5)));
		Console.WriteLine("16 and 64 bits: " + Vector64.Min(Vector64.Create((ushort)1, 40000, 3, 65535), Vector64.Create((ushort)30000)) + " " + Vector64.Max(Vector64.Create((short)1, -2, 3, -4), default) + " "
			+ Vector64.Min(Vector64.Create(uint.MaxValue, 1u), Vector64.Create(5u)) + " " + Vector64.Max(Vector64.Create(long.MinValue), Vector64.Create(-1L)) + " " + Vector64.Min(Vector64.Create(ulong.MaxValue), Vector64.Create(1ul)));

		Vector64<float> f = Vector64.Create(1.5f, float.NaN);
		Vector64<float> g = Vector64.Create(-2.5f, 3f);
		Console.WriteLine("float: " + Vector64.Min(f, g) + " " + Vector64.Max(f, g) + " " + Vector64.Min(g, f) + " " + Vector64.Max(g, f));
		Console.WriteLine("zeros: " + Vector64.Min(Vector64.Create(0f, -0f), Vector64.Create(-0f, 0f)).AsUInt32() + " " + Vector64.Max(Vector64.Create(0f, -0f), Vector64.Create(-0f, 0f)).AsUInt32() + " "
			+ Vector64.Min(Vector64.Create(0.0), Vector64.Create(-0.0)).AsUInt64() + " " + Vector64.Max(Vector64.Create(-0.0), Vector64.Create(0.0)).AsUInt64());
		Console.WriteLine("double: " + Vector64.Min(Vector64.Create(1.5), Vector64.Create(-1.5)) + " " + Vector64.Max(Vector64.Create(double.NaN), Vector64.Create(1.0)) + " " + Vector64.Max(Vector64.Create(double.NegativeInfinity), Vector64.Create(1.0)));
		// MinNative and MaxNative with NaN or zeros of different sign give what the CPU gives in .NET: not printed
		Console.WriteLine("native: " + Vector64.MinNative(a, b) + " " + Vector64.MaxNative(a, b) + " " + Vector64.MinNative(Vector64.Create(1.5f, -4f), g) + " " + Vector64.MaxNative(Vector64.Create(1.5f, -4f), g) + " "
			+ Vector64.MinNative(Vector64.Create(2.5), Vector64.Create(-2.5)) + " " + Vector64.MaxNative(Vector64.Create(2.5), Vector64.Create(-2.5)));
		Console.WriteLine("Clamp: " + Vector64.Clamp(Vector64.Create(-50, 50), Vector64.Create(-10), Vector64.Create(10)) + " " + Vector64.Clamp(Vector64.Create(0.5f, 7f), Vector64.Create(1f), Vector64.Create(2f)) + " "
			+ Vector64.Clamp(Vector64.Create((byte)0, 50, 100, 150, 200, 250, 5, 99), Vector64.Create((byte)10), Vector64.Create((byte)199)));
	}

	private static void Bits()
	{
		Console.WriteLine("---- bits ----");
		Vector64<uint> a = Vector64.Create(0xFF00FF00u, 0x12345678u);
		Vector64<uint> b = Vector64.Create(0x0FF00FF0u, 0xFFFF0000u);
		Console.WriteLine("uint: " + (a & b) + " " + (a | b) + " " + (a ^ b) + " " + (~a) + " " + Vector64.AndNot(a, b));
		Console.WriteLine("methods: " + Vector64.BitwiseAnd(a, b) + " " + Vector64.BitwiseOr(a, b) + " " + Vector64.Xor(a, b) + " " + Vector64.OnesComplement(a));
		Console.WriteLine("float bits: " + (Vector64.Create(1.5f, -2.5f) & Vector64.Create(-0f).AsInt32().AsSingle()).AsUInt32() + " " + (~Vector64.Create(0.0)).AsUInt64() + " " + (Vector64.Create(1.5) ^ Vector64.Create(-0.0)));
		Console.WriteLine("ConditionalSelect: " + Vector64.ConditionalSelect(Vector64.Create(-1, 0), Vector64.Create(1, 2), Vector64.Create(3, 4)) + " " + Vector64.ConditionalSelect(Vector64.Create(0x0000FFFFu, 0xFF0000FFu), a, b) + " "
			+ Vector64.ConditionalSelect(Vector64.Create(-1, 0).AsSingle(), Vector64.Create(1.5f, 2.5f), Vector64.Create(3.5f, 4.5f)));

		Vector64<sbyte> sbytes = Vector64.Create((sbyte)1, -2, 64, -128, 127, -1, 0, 85);
		Console.WriteLine("sbyte shifts: " + (sbytes << 1) + " " + (sbytes >> 2) + " " + (sbytes >>> 2));
		Console.WriteLine("byte shifts: " + (sbytes.AsByte() << 3) + " " + (sbytes.AsByte() >> 3) + " " + (sbytes.AsByte() >>> 3));
		Vector64<short> shorts = Vector64.Create((short)1, -2, 16384, -32768);
		Console.WriteLine("short shifts: " + (shorts << 2) + " " + (shorts >> 3) + " " + (shorts >>> 3) + " " + (shorts.AsUInt16() >> 3));
		Vector64<int> ints = Vector64.Create(-1000000, 0x40000001);
		Console.WriteLine("int shifts: " + (ints << 4) + " " + (ints >> 4) + " " + (ints >>> 4) + " " + (ints.AsUInt32() >> 4) + " " + (ints.AsUInt32() << 31));
		Console.WriteLine("long shifts: " + (Vector64.Create(-1000000000000L) << 5) + " " + (Vector64.Create(-1000000000000L) >> 5) + " " + (Vector64.Create(-1000000000000L) >>> 5) + " " + (Vector64.Create(ulong.MaxValue) >> 63));
		Console.WriteLine("methods: " + Vector64.ShiftLeft(ints, 1) + " " + Vector64.ShiftRightArithmetic(ints, 1) + " " + Vector64.ShiftRightLogical(ints, 1));
		// only as many bits of the count are used as it takes to shift an element
		Console.WriteLine("count out of range: " + (sbytes << 9) + " " + (shorts >> 19) + " " + (ints << 32) + " " + (ints >>> 36) + " " + (Vector64.Create(3L) << 65) + " " + (ints << -28));

		Console.WriteLine("ExtractMostSignificantBits: " + sbytes.ExtractMostSignificantBits() + " " + sbytes.AsByte().ExtractMostSignificantBits() + " " + shorts.ExtractMostSignificantBits() + " " + shorts.AsUInt16().ExtractMostSignificantBits() + " "
			+ ints.ExtractMostSignificantBits() + " " + Vector64.Create(1u, 0x80000000u).ExtractMostSignificantBits() + " " + Vector64.Create(-1L).ExtractMostSignificantBits() + " " + Vector64.Create(1ul).ExtractMostSignificantBits() + " "
			+ Vector64.Create(-0f, 1f).ExtractMostSignificantBits() + " " + Vector64.Create(float.NaN, -1f).ExtractMostSignificantBits() + " " + Vector64.Create(-2.5).ExtractMostSignificantBits());
	}

	private static void Comparison()
	{
		Console.WriteLine("---- comparison ----");
		Vector64<int> a = Vector64.Create(7, -3);
		Vector64<int> b = Vector64.Create(7, 5);
		Console.WriteLine("int: " + Vector64.Equals(a, b) + " " + Vector64.GreaterThan(a, b) + " " + Vector64.GreaterThanOrEqual(a, b) + " " + Vector64.LessThan(a, b) + " " + Vector64.LessThanOrEqual(a, b));
		Vector64<byte> bytes = Vector64.Create((byte)1, 200, 3, 255, 0, 6, 7, 8);
		Console.WriteLine("byte: " + Vector64.GreaterThan(bytes, Vector64.Create((byte)6)) + " " + Vector64.LessThanOrEqual(bytes, Vector64.Create((byte)6)) + " " + Vector64.Equals(bytes, Vector64.Create((byte)255)));
		Console.WriteLine("sbyte: " + Vector64.GreaterThan(bytes.AsSByte(), Vector64.Create((sbyte)6)) + " " + Vector64.LessThan(bytes.AsSByte(), default));
		Console.WriteLine("16 bits: " + Vector64.LessThan(Vector64.Create((short)1, -2, 3, -4), default) + " " + Vector64.LessThan(Vector64.Create((ushort)1, 65534, 3, 65532), Vector64.Create((ushort)5)) + " " + Vector64.GreaterThanOrEqual(Vector64.Create((ushort)1, 65534, 5, 65532), Vector64.Create((ushort)5)));
		Console.WriteLine("uint: " + Vector64.GreaterThan(Vector64.Create(1u, 4000000000u), Vector64.Create(5u)) + " " + Vector64.LessThanOrEqual(Vector64.Create(5u, 4000000000u), Vector64.Create(5u)));
		Console.WriteLine("64 bits: " + Vector64.GreaterThan(Vector64.Create(-1L), Vector64.Create(1L)) + " " + Vector64.GreaterThan(Vector64.Create(ulong.MaxValue), Vector64.Create(1ul)) + " " + Vector64.Equals(Vector64.Create(5L), Vector64.Create(5L)) + " " + Vector64.LessThanOrEqual(Vector64.Create(5ul), Vector64.Create(4ul)));

		Vector64<float> f = Vector64.Create(1.5f, float.NaN);
		Vector64<float> g = Vector64.Create(1.5f, 3f);
		Console.WriteLine("float: " + Vector64.Equals(f, g).AsInt32() + " " + Vector64.GreaterThan(f, g).AsInt32() + " " + Vector64.GreaterThanOrEqual(f, g).AsInt32() + " " + Vector64.LessThan(f, g).AsInt32() + " " + Vector64.LessThanOrEqual(f, g).AsInt32() + " " + Vector64.Equals(f, f).AsInt32());
		Console.WriteLine("double: " + Vector64.Equals(Vector64.Create(0.0), Vector64.Create(-0.0)).AsInt64() + " " + Vector64.LessThan(Vector64.Create(-0.0), Vector64.Create(0.0)).AsInt64() + " " + Vector64.GreaterThan(Vector64.Create(2.5), Vector64.Create(double.NegativeInfinity)).AsInt64() + " " + Vector64.Equals(Vector64.Create(double.NaN), Vector64.Create(double.NaN)).AsInt64());
		Console.WriteLine("IsNaN: " + Vector64.IsNaN(f).AsInt32() + " " + Vector64.IsNaN(Vector64.Create(double.NaN)).AsInt64() + " " + Vector64.IsNaN(Vector64.Create(1.0)).AsInt64() + " " + Vector64.IsNaN(a));
		Console.WriteLine("IsNegative: " + Vector64.IsNegative(a) + " " + Vector64.IsNegative(Vector64.Create(-0f, 0f)).AsInt32() + " " + Vector64.IsNegative(Vector64.Create(-1.5)).AsInt64() + " " + Vector64.IsNegative(Vector64.Create(uint.MaxValue)) + " " + Vector64.IsNegative(Vector64.Create((sbyte)-1, 1, -2, 2, -3, 3, -4, 4)));

		Console.WriteLine("all and any, int: " + Vector64.EqualsAll(a, b) + " " + Vector64.EqualsAny(a, b) + " " + Vector64.EqualsAll(a, a) + " " + Vector64.GreaterThanAll(a, b) + " " + Vector64.GreaterThanAny(a, b) + " "
			+ Vector64.GreaterThanOrEqualAll(a, b) + " " + Vector64.GreaterThanOrEqualAny(a, b) + " " + Vector64.LessThanAll(a, b) + " " + Vector64.LessThanAny(a, b) + " " + Vector64.LessThanOrEqualAll(a, b) + " " + Vector64.LessThanOrEqualAny(a, b));
		Console.WriteLine("all and any, float: " + Vector64.EqualsAll(f, f) + " " + Vector64.EqualsAny(f, f) + " " + Vector64.EqualsAll(g, g) + " " + Vector64.LessThanOrEqualAll(f, g) + " " + Vector64.LessThanOrEqualAny(f, g) + " " + Vector64.GreaterThanAny(f, g));
		Console.WriteLine("all and any, one element: " + Vector64.EqualsAll(Vector64.Create(5L), Vector64.Create(5L)) + " " + Vector64.EqualsAny(Vector64.Create(5L), Vector64.Create(6L)) + " " + Vector64.LessThanAll(Vector64.Create(1.5), Vector64.Create(2.5)) + " " + Vector64.GreaterThanAny(Vector64.Create(1.5), Vector64.Create(double.NaN)));
		Console.WriteLine("== and !=: " + (a == b) + " " + (a != b) + " " + (a == Vector64.Create(7, -3)) + " " + (a != Vector64.Create(7, -3)) + " " + (f == f) + " " + (f != f) + " " + (g == g) + " " + (Vector64.Create(0f, -0f) == Vector64.Create(-0f, 0f)));
	}

	private static void RoundingAndConversion()
	{
		Console.WriteLine("---- rounding and conversion ----");
		Vector64<float> f = Vector64.Create(2.5f, -3.5f);
		Vector64<float> g = Vector64.Create(-0.4f, 7.75f);
		Console.WriteLine("Floor: " + Vector64.Floor(f) + " " + Vector64.Floor(g) + " " + Vector64.Floor(Vector64.Create(-2.5)) + " " + Vector64.Floor(Vector64.Create(1e300)));
		Console.WriteLine("Ceiling: " + Vector64.Ceiling(f) + " " + Vector64.Ceiling(g).AsUInt32() + " " + Vector64.Ceiling(Vector64.Create(-2.5)) + " " + Vector64.Ceiling(Vector64.Create(2.000001)));
		Console.WriteLine("Round: " + Vector64.Round(f) + " " + Vector64.Round(g).AsUInt32() + " " + Vector64.Round(Vector64.Create(0.5)) + " " + Vector64.Round(Vector64.Create(1.5)) + " " + Vector64.Round(Vector64.Create(-2.5)));
		Console.WriteLine("Truncate: " + Vector64.Truncate(f) + " " + Vector64.Truncate(g).AsUInt32() + " " + Vector64.Truncate(Vector64.Create(-2.75)) + " " + Vector64.Truncate(Vector64.Create(double.NaN)));

		Console.WriteLine("ConvertToInt32: " + Vector64.ConvertToInt32(f) + " " + Vector64.ConvertToInt32(g) + " " + Vector64.ConvertToInt32(Vector64.Create(3e9f, -3e9f)) + " " + Vector64.ConvertToInt32(Vector64.Create(float.NaN, float.PositiveInfinity)));
		Console.WriteLine("ConvertToInt32Native in range: " + Vector64.ConvertToInt32Native(f) + " " + Vector64.ConvertToInt32Native(Vector64.Create(-2147483648f, 2147483520f)));
		Console.WriteLine("ConvertToUInt32: " + Vector64.ConvertToUInt32(f) + " " + Vector64.ConvertToUInt32(Vector64.Create(3e9f, 5e9f)) + " " + Vector64.ConvertToUInt32(Vector64.Create(float.NaN, float.NegativeInfinity)));
		Console.WriteLine("ConvertToInt64: " + Vector64.ConvertToInt64(Vector64.Create(-2.75)) + " " + Vector64.ConvertToInt64(Vector64.Create(1e19)) + " " + Vector64.ConvertToInt64(Vector64.Create(-1e19)) + " " + Vector64.ConvertToInt64(Vector64.Create(double.NaN)) + " " + Vector64.ConvertToInt64(Vector64.Create(4611686018427387904.0)));
		Console.WriteLine("ConvertToUInt64: " + Vector64.ConvertToUInt64(Vector64.Create(2.75)) + " " + Vector64.ConvertToUInt64(Vector64.Create(1e19)) + " " + Vector64.ConvertToUInt64(Vector64.Create(1e20)) + " " + Vector64.ConvertToUInt64(Vector64.Create(-1.0)) + " " + Vector64.ConvertToUInt64(Vector64.Create(double.NaN)));
		Console.WriteLine("ConvertToSingle: " + Vector64.ConvertToSingle(Vector64.Create(-7, 16777217)) + " " + Vector64.ConvertToSingle(Vector64.Create(7u, 4294967295u)) + " " + Vector64.ConvertToSingle(Vector64.Create(int.MinValue, int.MaxValue)));
		Console.WriteLine("ConvertToDouble: " + Vector64.ConvertToDouble(Vector64.Create(-7L)) + " " + Vector64.ConvertToDouble(Vector64.Create(long.MinValue)) + " " + Vector64.ConvertToDouble(Vector64.Create(ulong.MaxValue)) + " " + Vector64.ConvertToDouble(Vector64.Create(9007199254740993ul)));
	}

	private static void Shuffles()
	{
		Console.WriteLine("---- shuffle ----");
		Vector64<byte> bytes = Vector64.Create((byte)10, 20, 30, 40, 50, 60, 70, 80);
		Console.WriteLine("byte: " + Vector64.Shuffle(bytes, Vector64.Create((byte)7, 6, 5, 4, 3, 2, 1, 0)) + " " + Vector64.Shuffle(bytes, Vector64.Create((byte)0, 0, 7, 7, 8, 255, 3, 128)));
		Console.WriteLine("sbyte: " + Vector64.Shuffle(bytes.AsSByte(), Vector64.Create((sbyte)1, 3, 5, 7, -1, 8, 0, 2)));
		Console.WriteLine("16 bits: " + Vector64.Shuffle(Vector64.Create((short)1, -2, 3, -4), Vector64.Create((short)3, 2, 1, 0)) + " " + Vector64.Shuffle(Vector64.Create((ushort)1, 2, 3, 4), Vector64.Create((ushort)2, 2, 4, 65535)));
		Console.WriteLine("32 bits: " + Vector64.Shuffle(Vector64.Create(1, -2), Vector64.Create(1, 0)) + " " + Vector64.Shuffle(Vector64.Create(1u, 2u), Vector64.Create(1u, 2u)) + " " + Vector64.Shuffle(Vector64.Create(1.5f, 2.5f), Vector64.Create(1, 1)) + " " + Vector64.Shuffle(Vector64.Create(1.5f, 2.5f), Vector64.Create(-1, 0)));
	}
}
