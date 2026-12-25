using System;
using System.Numerics;
using System.Runtime.Intrinsics;

// The vector types every program can use: Vector128<T>, Vector256<T>, Vector512<T> and System.Numerics.Vector<T>.
//
// The output is the same in every SIMD level (--simd-level none, x86-64-v1, x86-64-v3, ...) and the same as on .NET:
// ExpectedOutput.txt is what this file prints when it runs on .NET itself. Whether an operation is one
// instruction or a loop over the elements must not show.
internal static unsafe class Program
{
	private static int seed = 20261205;

	/// <summary>15 pseudo random bits.</summary>
	private static int Next()
	{
		seed = seed * 1103515245 + 12345;
		return (seed >> 16) & 0x7FFF;
	}

	/// <summary>64 pseudo random bits.</summary>
	private static long Bits()
	{
		long bits = Next();
		bits = (bits << 15) ^ Next();
		bits = (bits << 15) ^ Next();
		bits = (bits << 15) ^ Next();
		return (bits << 15) ^ Next();
	}

	private static void Print<T>(string label, T[] values)
	{
		string line = label + ":";
		for (int i = 0; i < values.Length; i++) line += " " + values[i]!.ToString();
		Console.WriteLine(line);
	}

	private static string Bool(bool value) => value ? "1" : "0";

	private static void Print<T>(string label, Vector128<T> vector) => Console.WriteLine(label + ": " + vector.ToString());

	// The tests of Vector128<T>, Vector256<T> and Vector512<T> are one method per group of operations and not one
	// method per type. A method of that length becomes one C function, and the compiler of Firefox for asm.js takes
	// more memory the larger a function is (DOCS.md, "asm.js"): with one method per type it ran out of memory.

	/// <param name="x">Values with the extremes of the type among them.</param>
	/// <param name="y">Values of which some equal those of x.</param>
	/// <param name="d">Small values greater than zero.</param>
	/// <param name="p">Values that are not negative.</param>
	private static void TestVector128<T>(string name, T[] x, T[] y, T[] d, T[] p)
	{
		int count = Vector128<T>.Count;
		Console.WriteLine("---- Vector128<" + name + "> ----");
		Console.WriteLine("count " + count.ToString() + ", supported " + Bool(Vector128<T>.IsSupported));

		Vector128<T> a = Vector128.Create(x);
		Vector128<T> b = Vector128.Create(y, 0);
		Vector128<T> small = Vector128.Create(new ReadOnlySpan<T>(d));
		Vector128<T> positive = Vector128.Create(p, p.Length - count);
		Print("a", a);
		Print("b", b);
		Print("small", small);
		Print("positive", positive);
		Print("zero", Vector128<T>.Zero);
		Print("one", Vector128<T>.One);
		Print("all bits", Vector128<T>.AllBitsSet);
		Print("indices", Vector128<T>.Indices);
		Print("create", Vector128.Create(x[5]));
		Print("scalar", Vector128.CreateScalar(x[5]));
		Print("sequence", Vector128.CreateSequence(d[0], d[1]));

		Arithmetic128(a, b, small, positive, d);
		MinMax128(a, b, positive);
		Compare128(a, b);
		AllAny128(a, b, small);
		Equality128(name, a, b, small, x, y, d);
		Bits128(a, b);
		Elements128(a, b, small, positive, x, y, d);
		OutOfRange128(a, x);
	}

	private static void Arithmetic128<T>(Vector128<T> a, Vector128<T> b, Vector128<T> small, Vector128<T> positive, T[] d)
	{
		Print("a + b", a + b);
		Print("add", Vector128.Add(a, b));
		Print("a - b", a - b);
		Print("a * b", a * b);
		Print("a * s", a * d[2]);
		Print("s * a", d[3] * a);
		Print("a / small", a / small);
		Print("a / s", a / d[4]);
		Print("-a", -a);
		Print("+a", +a);
		Print("abs", Vector128.Abs(a));
		Print("sqrt", Vector128.Sqrt(positive));
		Console.WriteLine("sum " + Vector128.Sum(small)!.ToString() + " " + Vector128.Sum(a + b - a - b)!.ToString());
		Console.WriteLine("dot " + Vector128.Dot(small, small)!.ToString());
	}

	private static void MinMax128<T>(Vector128<T> a, Vector128<T> b, Vector128<T> positive)
	{
		Print("min", Vector128.Min(a, b));
		Print("max", Vector128.Max(a, b));
		Print("min native", Vector128.MinNative(a, b));
		Print("max native", Vector128.MaxNative(a, b));
		Print("clamp", Vector128.Clamp(a, Vector128.Min(b, positive), Vector128.Max(b, positive)));
	}

	private static void Compare128<T>(Vector128<T> a, Vector128<T> b)
	{
		Print("==", Vector128.Equals(a, b));
		Print(">", Vector128.GreaterThan(a, b));
		Print(">=", Vector128.GreaterThanOrEqual(a, b));
		Print("<", Vector128.LessThan(a, b));
		Print("<=", Vector128.LessThanOrEqual(a, b));
		Print("is nan", Vector128.IsNaN(a));
		Print("is negative", Vector128.IsNegative(a));
		Print("select", Vector128.ConditionalSelect(Vector128.GreaterThan(a, b), a, b));
	}

	private static void AllAny128<T>(Vector128<T> a, Vector128<T> b, Vector128<T> small)
	{
		Console.WriteLine("all " + Bool(Vector128.EqualsAll(a, a)) + Bool(Vector128.EqualsAll(a, b)) + Bool(Vector128.EqualsAll(small, small))
			+ Bool(Vector128.GreaterThanAll(a, b)) + Bool(Vector128.GreaterThanAll(small, Vector128<T>.Zero))
			+ Bool(Vector128.GreaterThanOrEqualAll(small, small)) + Bool(Vector128.GreaterThanOrEqualAll(a, b))
			+ Bool(Vector128.LessThanAll(a, b)) + Bool(Vector128.LessThanAll(Vector128<T>.Zero, small))
			+ Bool(Vector128.LessThanOrEqualAll(small, small)) + Bool(Vector128.LessThanOrEqualAll(a, b)));
		Console.WriteLine("any " + Bool(Vector128.EqualsAny(a, b)) + Bool(Vector128.EqualsAny(small, Vector128<T>.Zero))
			+ Bool(Vector128.GreaterThanAny(a, b)) + Bool(Vector128.GreaterThanAny(Vector128<T>.Zero, small))
			+ Bool(Vector128.GreaterThanOrEqualAny(a, b)) + Bool(Vector128.GreaterThanOrEqualAny(Vector128<T>.Zero, small))
			+ Bool(Vector128.LessThanAny(a, b)) + Bool(Vector128.LessThanAny(small, Vector128<T>.Zero))
			+ Bool(Vector128.LessThanOrEqualAny(a, b)) + Bool(Vector128.LessThanOrEqualAny(small, Vector128<T>.Zero)));
	}

	private static void Equality128<T>(string name, Vector128<T> a, Vector128<T> b, Vector128<T> small, T[] x, T[] y, T[] d)
	{
		Console.WriteLine("operators " + Bool(a == b) + Bool(a != b) + Bool(small == Vector128.Create(d)) + Bool(small != Vector128.Create(d)) + Bool(b == Vector128.Create(y)));
		Console.WriteLine("equals " + Bool(a.Equals(a)) + Bool(a.Equals(b)) + Bool(a.Equals((object)Vector128.Create(x))) + Bool(a.Equals((object)name))
			+ Bool(a.GetHashCode() == Vector128.Create(x).GetHashCode()));
	}

	private static void Bits128<T>(Vector128<T> a, Vector128<T> b)
	{
		Print("&", a & b);
		Print("|", a | b);
		Print("^", a ^ b);
		Print("and not", Vector128.AndNot(a, b));
		Print("~", ~a);
		Print("<< 3", a << 3);
		Print(">> 2", a >> 2);
		Print(">>> 2", a >>> 2);
		Print("<< 65", a << 65);
		Print(">> 65", a >> 65);
		Print(">>> 65", a >>> 65);
		Console.WriteLine("sign bits " + a.ExtractMostSignificantBits().ToString() + " " + Vector128<T>.AllBitsSet.ExtractMostSignificantBits().ToString());
	}

	private static void Elements128<T>(Vector128<T> a, Vector128<T> b, Vector128<T> small, Vector128<T> positive, T[] x, T[] y, T[] d)
	{
		int count = Vector128<T>.Count;

		// elements
		Console.WriteLine("elements " + a.GetElement(1)!.ToString() + " " + a[count - 1]!.ToString() + " " + a.ToScalar()!.ToString());
		Print("with", a.WithElement(count - 1, y[1]).WithElement(0, d[0]));

		// memory
		T[] copy = new T[count + 2];
		a.CopyTo(copy, 1);
		Print("copy", copy);
		b.CopyTo(copy);
		Print("copy", copy);
		Console.WriteLine("try copy " + Bool(small.TryCopyTo(new Span<T>(copy, 2, count))) + Bool(small.TryCopyTo(new Span<T>(copy, 3, count - 1))));
		Print("copy", copy);
		a.CopyTo(new Span<T>(copy));
		Print("copy", copy);
		Print("load", Vector128.LoadUnsafe(ref x[1]));
		Print("load", Vector128.LoadUnsafe(ref x[0], 3));
		small.StoreUnsafe(ref copy[2]);
		positive.StoreUnsafe(ref copy[0], 1);
		Print("store", copy);
	}

	private static void OutOfRange128<T>(Vector128<T> a, T[] x)
	{
		int count = Vector128<T>.Count;
		try { a.GetElement(count); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("GetElement: ArgumentOutOfRangeException"); }
		try { a.WithElement(-1, x[0]); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("WithElement: ArgumentOutOfRangeException"); }
		try { a.CopyTo(new T[count - 1]); Console.WriteLine("no exception"); }
		catch (ArgumentException) { Console.WriteLine("CopyTo: ArgumentException"); }
		try { Vector128.Create(x, x.Length - count + 1); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("Create: ArgumentOutOfRangeException"); }
		try { Vector128.Create(new ReadOnlySpan<T>(x, 0, count - 1)); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("Create: ArgumentOutOfRangeException"); }
	}

	private static void Print<T>(string label, Vector256<T> vector) => Console.WriteLine(label + ": " + vector.ToString());

	/// <param name="x">Values with the extremes of the type among them.</param>
	/// <param name="y">Values of which some equal those of x.</param>
	/// <param name="d">Small values greater than zero.</param>
	/// <param name="p">Values that are not negative.</param>
	private static void TestVector256<T>(string name, T[] x, T[] y, T[] d, T[] p)
	{
		int count = Vector256<T>.Count;
		Console.WriteLine("---- Vector256<" + name + "> ----");
		Console.WriteLine("count " + count.ToString() + ", supported " + Bool(Vector256<T>.IsSupported));

		Vector256<T> a = Vector256.Create(x);
		Vector256<T> b = Vector256.Create(y, 0);
		Vector256<T> small = Vector256.Create(new ReadOnlySpan<T>(d));
		Vector256<T> positive = Vector256.Create(p, p.Length - count);
		Print("a", a);
		Print("b", b);
		Print("small", small);
		Print("positive", positive);
		Print("zero", Vector256<T>.Zero);
		Print("one", Vector256<T>.One);
		Print("all bits", Vector256<T>.AllBitsSet);
		Print("indices", Vector256<T>.Indices);
		Print("create", Vector256.Create(x[5]));
		Print("scalar", Vector256.CreateScalar(x[5]));
		Print("sequence", Vector256.CreateSequence(d[0], d[1]));

		Arithmetic256(a, b, small, positive, d);
		MinMax256(a, b, positive);
		Compare256(a, b);
		AllAny256(a, b, small);
		Equality256(name, a, b, small, x, y, d);
		Bits256(a, b);
		Elements256(a, b, small, positive, x, y, d);
		OutOfRange256(a, x);
	}

	private static void Arithmetic256<T>(Vector256<T> a, Vector256<T> b, Vector256<T> small, Vector256<T> positive, T[] d)
	{
		Print("a + b", a + b);
		Print("add", Vector256.Add(a, b));
		Print("a - b", a - b);
		Print("a * b", a * b);
		Print("a * s", a * d[2]);
		Print("s * a", d[3] * a);
		Print("a / small", a / small);
		Print("a / s", a / d[4]);
		Print("-a", -a);
		Print("+a", +a);
		Print("abs", Vector256.Abs(a));
		Print("sqrt", Vector256.Sqrt(positive));
		Console.WriteLine("sum " + Vector256.Sum(small)!.ToString() + " " + Vector256.Sum(a + b - a - b)!.ToString());
		Console.WriteLine("dot " + Vector256.Dot(small, small)!.ToString());
	}

	private static void MinMax256<T>(Vector256<T> a, Vector256<T> b, Vector256<T> positive)
	{
		Print("min", Vector256.Min(a, b));
		Print("max", Vector256.Max(a, b));
		Print("min native", Vector256.MinNative(a, b));
		Print("max native", Vector256.MaxNative(a, b));
		Print("clamp", Vector256.Clamp(a, Vector256.Min(b, positive), Vector256.Max(b, positive)));
	}

	private static void Compare256<T>(Vector256<T> a, Vector256<T> b)
	{
		Print("==", Vector256.Equals(a, b));
		Print(">", Vector256.GreaterThan(a, b));
		Print(">=", Vector256.GreaterThanOrEqual(a, b));
		Print("<", Vector256.LessThan(a, b));
		Print("<=", Vector256.LessThanOrEqual(a, b));
		Print("is nan", Vector256.IsNaN(a));
		Print("is negative", Vector256.IsNegative(a));
		Print("select", Vector256.ConditionalSelect(Vector256.GreaterThan(a, b), a, b));
	}

	private static void AllAny256<T>(Vector256<T> a, Vector256<T> b, Vector256<T> small)
	{
		Console.WriteLine("all " + Bool(Vector256.EqualsAll(a, a)) + Bool(Vector256.EqualsAll(a, b)) + Bool(Vector256.EqualsAll(small, small))
			+ Bool(Vector256.GreaterThanAll(a, b)) + Bool(Vector256.GreaterThanAll(small, Vector256<T>.Zero))
			+ Bool(Vector256.GreaterThanOrEqualAll(small, small)) + Bool(Vector256.GreaterThanOrEqualAll(a, b))
			+ Bool(Vector256.LessThanAll(a, b)) + Bool(Vector256.LessThanAll(Vector256<T>.Zero, small))
			+ Bool(Vector256.LessThanOrEqualAll(small, small)) + Bool(Vector256.LessThanOrEqualAll(a, b)));
		Console.WriteLine("any " + Bool(Vector256.EqualsAny(a, b)) + Bool(Vector256.EqualsAny(small, Vector256<T>.Zero))
			+ Bool(Vector256.GreaterThanAny(a, b)) + Bool(Vector256.GreaterThanAny(Vector256<T>.Zero, small))
			+ Bool(Vector256.GreaterThanOrEqualAny(a, b)) + Bool(Vector256.GreaterThanOrEqualAny(Vector256<T>.Zero, small))
			+ Bool(Vector256.LessThanAny(a, b)) + Bool(Vector256.LessThanAny(small, Vector256<T>.Zero))
			+ Bool(Vector256.LessThanOrEqualAny(a, b)) + Bool(Vector256.LessThanOrEqualAny(small, Vector256<T>.Zero)));
	}

	private static void Equality256<T>(string name, Vector256<T> a, Vector256<T> b, Vector256<T> small, T[] x, T[] y, T[] d)
	{
		Console.WriteLine("operators " + Bool(a == b) + Bool(a != b) + Bool(small == Vector256.Create(d)) + Bool(small != Vector256.Create(d)) + Bool(b == Vector256.Create(y)));
		Console.WriteLine("equals " + Bool(a.Equals(a)) + Bool(a.Equals(b)) + Bool(a.Equals((object)Vector256.Create(x))) + Bool(a.Equals((object)name))
			+ Bool(a.GetHashCode() == Vector256.Create(x).GetHashCode()));
	}

	private static void Bits256<T>(Vector256<T> a, Vector256<T> b)
	{
		Print("&", a & b);
		Print("|", a | b);
		Print("^", a ^ b);
		Print("and not", Vector256.AndNot(a, b));
		Print("~", ~a);
		Print("<< 3", a << 3);
		Print(">> 2", a >> 2);
		Print(">>> 2", a >>> 2);
		Print("<< 65", a << 65);
		Print(">> 65", a >> 65);
		Print(">>> 65", a >>> 65);
		Console.WriteLine("sign bits " + a.ExtractMostSignificantBits().ToString() + " " + Vector256<T>.AllBitsSet.ExtractMostSignificantBits().ToString());
	}

	private static void Elements256<T>(Vector256<T> a, Vector256<T> b, Vector256<T> small, Vector256<T> positive, T[] x, T[] y, T[] d)
	{
		int count = Vector256<T>.Count;

		// elements
		Console.WriteLine("elements " + a.GetElement(1)!.ToString() + " " + a[count - 1]!.ToString() + " " + a.ToScalar()!.ToString());
		Print("with", a.WithElement(count - 1, y[1]).WithElement(0, d[0]));

		// memory
		T[] copy = new T[count + 2];
		a.CopyTo(copy, 1);
		Print("copy", copy);
		b.CopyTo(copy);
		Print("copy", copy);
		Console.WriteLine("try copy " + Bool(small.TryCopyTo(new Span<T>(copy, 2, count))) + Bool(small.TryCopyTo(new Span<T>(copy, 3, count - 1))));
		Print("copy", copy);
		a.CopyTo(new Span<T>(copy));
		Print("copy", copy);
		Print("load", Vector256.LoadUnsafe(ref x[1]));
		Print("load", Vector256.LoadUnsafe(ref x[0], 3));
		small.StoreUnsafe(ref copy[2]);
		positive.StoreUnsafe(ref copy[0], 1);
		Print("store", copy);
	}

	private static void OutOfRange256<T>(Vector256<T> a, T[] x)
	{
		int count = Vector256<T>.Count;
		try { a.GetElement(count); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("GetElement: ArgumentOutOfRangeException"); }
		try { a.WithElement(-1, x[0]); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("WithElement: ArgumentOutOfRangeException"); }
		try { a.CopyTo(new T[count - 1]); Console.WriteLine("no exception"); }
		catch (ArgumentException) { Console.WriteLine("CopyTo: ArgumentException"); }
		try { Vector256.Create(x, x.Length - count + 1); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("Create: ArgumentOutOfRangeException"); }
		try { Vector256.Create(new ReadOnlySpan<T>(x, 0, count - 1)); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("Create: ArgumentOutOfRangeException"); }
	}

	private static void Print<T>(string label, Vector512<T> vector) => Console.WriteLine(label + ": " + vector.ToString());

	/// <param name="x">Values with the extremes of the type among them.</param>
	/// <param name="y">Values of which some equal those of x.</param>
	/// <param name="d">Small values greater than zero.</param>
	/// <param name="p">Values that are not negative.</param>
	private static void TestVector512<T>(string name, T[] x, T[] y, T[] d, T[] p)
	{
		int count = Vector512<T>.Count;
		Console.WriteLine("---- Vector512<" + name + "> ----");
		Console.WriteLine("count " + count.ToString() + ", supported " + Bool(Vector512<T>.IsSupported));

		Vector512<T> a = Vector512.Create(x);
		Vector512<T> b = Vector512.Create(y, 0);
		Vector512<T> small = Vector512.Create(new ReadOnlySpan<T>(d));
		Vector512<T> positive = Vector512.Create(p, p.Length - count);
		Print("a", a);
		Print("b", b);
		Print("small", small);
		Print("positive", positive);
		Print("zero", Vector512<T>.Zero);
		Print("one", Vector512<T>.One);
		Print("all bits", Vector512<T>.AllBitsSet);
		Print("indices", Vector512<T>.Indices);
		Print("create", Vector512.Create(x[5]));
		Print("scalar", Vector512.CreateScalar(x[5]));
		Print("sequence", Vector512.CreateSequence(d[0], d[1]));

		Arithmetic512(a, b, small, positive, d);
		MinMax512(a, b, positive);
		Compare512(a, b);
		AllAny512(a, b, small);
		Equality512(name, a, b, small, x, y, d);
		Bits512(a, b);
		Elements512(a, b, small, positive, x, y, d);
		OutOfRange512(a, x);
	}

	private static void Arithmetic512<T>(Vector512<T> a, Vector512<T> b, Vector512<T> small, Vector512<T> positive, T[] d)
	{
		Print("a + b", a + b);
		Print("add", Vector512.Add(a, b));
		Print("a - b", a - b);
		Print("a * b", a * b);
		Print("a * s", a * d[2]);
		Print("s * a", d[3] * a);
		Print("a / small", a / small);
		Print("a / s", a / d[4]);
		Print("-a", -a);
		Print("+a", +a);
		Print("abs", Vector512.Abs(a));
		Print("sqrt", Vector512.Sqrt(positive));
		Console.WriteLine("sum " + Vector512.Sum(small)!.ToString() + " " + Vector512.Sum(a + b - a - b)!.ToString());
		Console.WriteLine("dot " + Vector512.Dot(small, small)!.ToString());
	}

	private static void MinMax512<T>(Vector512<T> a, Vector512<T> b, Vector512<T> positive)
	{
		Print("min", Vector512.Min(a, b));
		Print("max", Vector512.Max(a, b));
		Print("min native", Vector512.MinNative(a, b));
		Print("max native", Vector512.MaxNative(a, b));
		Print("clamp", Vector512.Clamp(a, Vector512.Min(b, positive), Vector512.Max(b, positive)));
	}

	private static void Compare512<T>(Vector512<T> a, Vector512<T> b)
	{
		Print("==", Vector512.Equals(a, b));
		Print(">", Vector512.GreaterThan(a, b));
		Print(">=", Vector512.GreaterThanOrEqual(a, b));
		Print("<", Vector512.LessThan(a, b));
		Print("<=", Vector512.LessThanOrEqual(a, b));
		Print("is nan", Vector512.IsNaN(a));
		Print("is negative", Vector512.IsNegative(a));
		Print("select", Vector512.ConditionalSelect(Vector512.GreaterThan(a, b), a, b));
	}

	private static void AllAny512<T>(Vector512<T> a, Vector512<T> b, Vector512<T> small)
	{
		Console.WriteLine("all " + Bool(Vector512.EqualsAll(a, a)) + Bool(Vector512.EqualsAll(a, b)) + Bool(Vector512.EqualsAll(small, small))
			+ Bool(Vector512.GreaterThanAll(a, b)) + Bool(Vector512.GreaterThanAll(small, Vector512<T>.Zero))
			+ Bool(Vector512.GreaterThanOrEqualAll(small, small)) + Bool(Vector512.GreaterThanOrEqualAll(a, b))
			+ Bool(Vector512.LessThanAll(a, b)) + Bool(Vector512.LessThanAll(Vector512<T>.Zero, small))
			+ Bool(Vector512.LessThanOrEqualAll(small, small)) + Bool(Vector512.LessThanOrEqualAll(a, b)));
		Console.WriteLine("any " + Bool(Vector512.EqualsAny(a, b)) + Bool(Vector512.EqualsAny(small, Vector512<T>.Zero))
			+ Bool(Vector512.GreaterThanAny(a, b)) + Bool(Vector512.GreaterThanAny(Vector512<T>.Zero, small))
			+ Bool(Vector512.GreaterThanOrEqualAny(a, b)) + Bool(Vector512.GreaterThanOrEqualAny(Vector512<T>.Zero, small))
			+ Bool(Vector512.LessThanAny(a, b)) + Bool(Vector512.LessThanAny(small, Vector512<T>.Zero))
			+ Bool(Vector512.LessThanOrEqualAny(a, b)) + Bool(Vector512.LessThanOrEqualAny(small, Vector512<T>.Zero)));
	}

	private static void Equality512<T>(string name, Vector512<T> a, Vector512<T> b, Vector512<T> small, T[] x, T[] y, T[] d)
	{
		Console.WriteLine("operators " + Bool(a == b) + Bool(a != b) + Bool(small == Vector512.Create(d)) + Bool(small != Vector512.Create(d)) + Bool(b == Vector512.Create(y)));
		Console.WriteLine("equals " + Bool(a.Equals(a)) + Bool(a.Equals(b)) + Bool(a.Equals((object)Vector512.Create(x))) + Bool(a.Equals((object)name))
			+ Bool(a.GetHashCode() == Vector512.Create(x).GetHashCode()));
	}

	private static void Bits512<T>(Vector512<T> a, Vector512<T> b)
	{
		Print("&", a & b);
		Print("|", a | b);
		Print("^", a ^ b);
		Print("and not", Vector512.AndNot(a, b));
		Print("~", ~a);
		Print("<< 3", a << 3);
		Print(">> 2", a >> 2);
		Print(">>> 2", a >>> 2);
		Print("<< 65", a << 65);
		Print(">> 65", a >> 65);
		Print(">>> 65", a >>> 65);
		Console.WriteLine("sign bits " + a.ExtractMostSignificantBits().ToString() + " " + Vector512<T>.AllBitsSet.ExtractMostSignificantBits().ToString());
	}

	private static void Elements512<T>(Vector512<T> a, Vector512<T> b, Vector512<T> small, Vector512<T> positive, T[] x, T[] y, T[] d)
	{
		int count = Vector512<T>.Count;

		// elements
		Console.WriteLine("elements " + a.GetElement(1)!.ToString() + " " + a[count - 1]!.ToString() + " " + a.ToScalar()!.ToString());
		Print("with", a.WithElement(count - 1, y[1]).WithElement(0, d[0]));

		// memory
		T[] copy = new T[count + 2];
		a.CopyTo(copy, 1);
		Print("copy", copy);
		b.CopyTo(copy);
		Print("copy", copy);
		Console.WriteLine("try copy " + Bool(small.TryCopyTo(new Span<T>(copy, 2, count))) + Bool(small.TryCopyTo(new Span<T>(copy, 3, count - 1))));
		Print("copy", copy);
		a.CopyTo(new Span<T>(copy));
		Print("copy", copy);
		Print("load", Vector512.LoadUnsafe(ref x[1]));
		Print("load", Vector512.LoadUnsafe(ref x[0], 3));
		small.StoreUnsafe(ref copy[2]);
		positive.StoreUnsafe(ref copy[0], 1);
		Print("store", copy);
	}

	private static void OutOfRange512<T>(Vector512<T> a, T[] x)
	{
		int count = Vector512<T>.Count;
		try { a.GetElement(count); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("GetElement: ArgumentOutOfRangeException"); }
		try { a.WithElement(-1, x[0]); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("WithElement: ArgumentOutOfRangeException"); }
		try { a.CopyTo(new T[count - 1]); Console.WriteLine("no exception"); }
		catch (ArgumentException) { Console.WriteLine("CopyTo: ArgumentException"); }
		try { Vector512.Create(x, x.Length - count + 1); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("Create: ArgumentOutOfRangeException"); }
		try { Vector512.Create(new ReadOnlySpan<T>(x, 0, count - 1)); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("Create: ArgumentOutOfRangeException"); }
	}

	private const int OperationCount = 31;

	/// <summary>One operation on Vector&lt;T&gt;. The width of the vector depends on the SIMD level, the elements of the result do not.</summary>
	private static Vector<T> Apply<T>(int operation, Vector<T> a, Vector<T> b, Vector<T> small, Vector<T> positive, T scalar)
	{
		switch (operation)
		{
			case 0: return a + b;
			case 1: return Vector.Subtract(a, b);
			case 2: return a * b;
			case 3: return a * scalar;
			case 4: return scalar * a;
			case 5: return a / small;
			case 6: return Vector.Divide(a, scalar);
			case 7: return -a;
			case 8: return Vector.Abs(a);
			case 9: return Vector.SquareRoot(positive);
			case 10: return Vector.Min(a, b);
			case 11: return Vector.Max(a, b);
			case 12: return Vector.MinNative(a, b);
			case 13: return Vector.MaxNative(a, b);
			case 14: return Vector.Clamp(a, Vector.Min(b, positive), Vector.Max(b, positive));
			case 15: return Vector.Equals(a, b);
			case 16: return Vector.GreaterThan(a, b);
			case 17: return Vector.GreaterThanOrEqual(a, b);
			case 18: return Vector.LessThan(a, b);
			case 19: return Vector.LessThanOrEqual(a, b);
			case 20: return Vector.ConditionalSelect(Vector.LessThan(a, b), a, b);
			case 21: return a & b;
			case 22: return a | b;
			case 23: return a ^ b;
			case 24: return Vector.AndNot(a, b);
			case 25: return ~a;
			case 26: return a << 3;
			case 27: return a >> 2;
			case 28: return a >>> 2;
			case 29: return Vector.IsNaN(a) | Vector.IsNegative(a);
			default: return new Vector<T>(scalar) + Vector<T>.One + Vector<T>.Zero + Vector.Create(scalar);
		}
	}

	private static readonly string[] operationNames =
	{
		"a + b", "a - b", "a * b", "a * s", "s * a", "a / small", "a / s", "-a", "abs", "sqrt", "min", "max", "min native", "max native", "clamp",
		"==", ">", ">=", "<", "<=", "select", "&", "|", "^", "and not", "~", "<< 3", ">> 2", ">>> 2", "nan or negative", "create"
	};

	private static void TestVector<T>(string name, T[] x, T[] y, T[] d, T[] p)
	{
		int count = Vector<T>.Count;
		const int length = 32;
		Console.WriteLine("---- Vector<" + name + "> ----");
		Console.WriteLine("supported " + Bool(Vector<T>.IsSupported) + ", elements in 16 bytes " + (count / (sizeof(Vector<T>) / 16)).ToString());

		// the loop every program using Vector<T> has: the arrays are worked on Vector<T>.Count elements at a time
		T[] result = new T[length];
		for (int operation = 0; operation < OperationCount; operation++)
		{
			for (int i = 0; i < length; i += count)
			{
				Vector<T> value = Apply(operation, new Vector<T>(x, i), new Vector<T>(y, i), new Vector<T>(d, i), new Vector<T>(p, i), d[5]);
				value.CopyTo(result, i);
			}
			Print(operationNames[operation], result);
		}

		// sums over the whole array: the order of the additions depends on the width, so only exact sums are printed
		Vector<T> sum = Vector<T>.Zero;
		Vector<T> dot = Vector<T>.Zero;
		for (int i = 0; i < length; i += count)
		{
			Vector<T> small = new Vector<T>(new ReadOnlySpan<T>(d, i, count));
			sum += small;
			dot += new Vector<T>(Vector.Dot(small, small));
		}
		Console.WriteLine("sum " + Vector.Sum(sum)!.ToString() + ", dot " + dot[0]!.ToString());

		// elements and memory
		Vector<T> first = new Vector<T>(new Span<T>(x));
		Console.WriteLine("elements " + first[0]!.ToString() + " " + first.GetElement(1)!.ToString() + " " + first.ToScalar()!.ToString()
			+ " " + first.WithElement(1, d[0])[1]!.ToString() + " " + Vector<T>.Indices[1]!.ToString() + " " + Vector.CreateSequence(d[0], d[1])[1]!.ToString());
		T[] copy = new T[length + 1];
		for (int i = 0; i < length; i += count) Vector.LoadUnsafe(ref x[0], (nuint)i).CopyTo(new Span<T>(copy, i + 1, count));
		Print("copy", copy);
		for (int i = 0; i < length; i += count) Vector.StoreUnsafe(Vector.LoadUnsafe(ref y[i]), ref copy[i]);
		Print("copy", copy);
		Console.WriteLine("try copy " + Bool(first.TryCopyTo(new Span<T>(copy))) + Bool(first.TryCopyTo(new Span<T>(copy, 0, count - 1))));
		Console.WriteLine("equals " + Bool(first.Equals(first)) + Bool(first.Equals(new Vector<T>(y))) + Bool(first.Equals((object)new Vector<T>(x)))
			+ Bool(first == new Vector<T>(y)) + Bool(first != new Vector<T>(y)) + Bool(first.GetHashCode() == new Vector<T>(x).GetHashCode()));
		Console.WriteLine("128 " + Bool(first.AsVector128() == Vector128.Create(x)) + Bool(Vector128.Create(y).AsVector().AsVector128() == Vector128.Create(y))
			+ Bool(Vector256.Create(y).AsVector().AsVector128() == Vector128.Create(y)) + Bool(first.AsVector256().GetLower() == Vector128.Create(x)));

		try { new Vector<T>(x, x.Length - count + 1); Console.WriteLine("no exception"); }
		catch (ArgumentOutOfRangeException) { Console.WriteLine("constructor: ArgumentOutOfRangeException"); }
		try { first.CopyTo(new T[count - 1]); Console.WriteLine("no exception"); }
		catch (ArgumentException) { Console.WriteLine("CopyTo: ArgumentException"); }
	}

	// ---- operations that only exist for some element types ----

	private static void TestRounding()
	{
		Console.WriteLine("---- rounding ----");
		Vector128<float> f1 = Vector128.Create(-2.5f, -1.5f, -0.5f, -0.25f);
		Vector128<float> f2 = Vector128.Create(0.5f, 1.5f, 2.5f, 2.4999998f);
		Vector128<float> f3 = Vector128.Create(float.NaN, float.PositiveInfinity, -0f, 8388609.5f);
		Print("floor", Vector128.Floor(f1)); Print("floor", Vector128.Floor(f2)); Print("floor", Vector128.Floor(f3));
		Print("ceiling", Vector128.Ceiling(f1)); Print("ceiling", Vector128.Ceiling(f2)); Print("ceiling", Vector128.Ceiling(f3));
		Print("round", Vector128.Round(f1)); Print("round", Vector128.Round(f2)); Print("round", Vector128.Round(f3));
		Print("truncate", Vector128.Truncate(f1)); Print("truncate", Vector128.Truncate(f2)); Print("truncate", Vector128.Truncate(f3));

		Vector128<double> d1 = Vector128.Create(-2.5, -0.5);
		Vector128<double> d2 = Vector128.Create(1.5, 2.5);
		Vector128<double> d3 = Vector128.Create(double.NegativeInfinity, 4503599627370497.5);
		Print("floor", Vector128.Floor(d1)); Print("floor", Vector128.Floor(d2)); Print("floor", Vector128.Floor(d3));
		Print("ceiling", Vector128.Ceiling(d1)); Print("ceiling", Vector128.Ceiling(d2)); Print("ceiling", Vector128.Ceiling(d3));
		Print("round", Vector128.Round(d1)); Print("round", Vector128.Round(d2)); Print("round", Vector128.Round(d3));
		Print("truncate", Vector128.Truncate(d1)); Print("truncate", Vector128.Truncate(d2)); Print("truncate", Vector128.Truncate(d3));

		Vector256<float> f = Vector256.Create(f1, f2);
		Vector256<double> d = Vector256.Create(d1, d2);
		Print("floor", Vector256.Floor(f)); Print("floor", Vector256.Floor(d));
		Print("ceiling", Vector256.Ceiling(f)); Print("ceiling", Vector256.Ceiling(d));
		Print("round", Vector256.Round(f)); Print("round", Vector256.Round(d));
		Print("truncate", Vector256.Truncate(f)); Print("truncate", Vector256.Truncate(d));

		Vector512<float> wideFloats = Vector512.Create(f, Vector256.Create(f3, f1));
		Vector512<double> wideDoubles = Vector512.Create(d, Vector256.Create(d3, d1));
		Print("floor", Vector512.Floor(wideFloats)); Print("floor", Vector512.Floor(wideDoubles));
		Print("ceiling", Vector512.Ceiling(wideFloats)); Print("ceiling", Vector512.Ceiling(wideDoubles));
		Print("round", Vector512.Round(wideFloats)); Print("round", Vector512.Round(wideDoubles));
		Print("truncate", Vector512.Truncate(wideFloats)); Print("truncate", Vector512.Truncate(wideDoubles));

		float[] floats = { -2.5f, -1.5f, -0.5f, -0.25f, 0.5f, 1.5f, 2.5f, 2.4999998f };
		double[] doubles = { -2.5, -0.5, 1.5, 2.5 };
		float[] floatResult = new float[8];
		double[] doubleResult = new double[4];
		for (int i = 0; i < 8; i += Vector<float>.Count) Vector.Floor(new Vector<float>(floats, i)).CopyTo(floatResult, i);
		Print("floor", floatResult);
		for (int i = 0; i < 8; i += Vector<float>.Count) Vector.Ceiling(new Vector<float>(floats, i)).CopyTo(floatResult, i);
		Print("ceiling", floatResult);
		for (int i = 0; i < 8; i += Vector<float>.Count) Vector.Round(new Vector<float>(floats, i)).CopyTo(floatResult, i);
		Print("round", floatResult);
		for (int i = 0; i < 8; i += Vector<float>.Count) Vector.Truncate(new Vector<float>(floats, i)).CopyTo(floatResult, i);
		Print("truncate", floatResult);
		for (int i = 0; i < 4; i += Vector<double>.Count) Vector.Floor(new Vector<double>(doubles, i)).CopyTo(doubleResult, i);
		Print("floor", doubleResult);
		for (int i = 0; i < 4; i += Vector<double>.Count) Vector.Round(new Vector<double>(doubles, i)).CopyTo(doubleResult, i);
		Print("round", doubleResult);
	}

	private static void TestConversion()
	{
		Console.WriteLine("---- conversion ----");
		Vector128<float> f1 = Vector128.Create(1.9f, -1.9f, 3e9f, float.NaN);
		Vector128<float> f2 = Vector128.Create(-3e9f, 0.5f, 2147483520f, float.NegativeInfinity);
		Vector128<float> f3 = Vector128.Create(123456.78f, -0.99f, 16777216f, -2147483648f);
		Print("to int", Vector128.ConvertToInt32(f1)); Print("to int", Vector128.ConvertToInt32(f2)); Print("to int", Vector128.ConvertToInt32(f3));
		Print("to int native", Vector128.ConvertToInt32Native(f1)); Print("to int native", Vector128.ConvertToInt32Native(f2)); Print("to int native", Vector128.ConvertToInt32Native(f3));
		Print("to uint", Vector128.ConvertToUInt32(f1)); Print("to uint", Vector128.ConvertToUInt32(f2)); Print("to uint", Vector128.ConvertToUInt32(f3));
		Vector128<double> d1 = Vector128.Create(1.9, -1.9);
		Vector128<double> d2 = Vector128.Create(1e19, double.NaN);
		Vector128<double> d3 = Vector128.Create(-1e19, 9007199254740993.0);
		Print("to long", Vector128.ConvertToInt64(d1)); Print("to long", Vector128.ConvertToInt64(d2)); Print("to long", Vector128.ConvertToInt64(d3));
		Print("to ulong", Vector128.ConvertToUInt64(d1)); Print("to ulong", Vector128.ConvertToUInt64(d2)); Print("to ulong", Vector128.ConvertToUInt64(d3));
		Print("to float", Vector128.ConvertToSingle(Vector128.Create(1, -1, int.MaxValue, int.MinValue)));
		Print("to float", Vector128.ConvertToSingle(Vector128.Create(16777217, -16777219, 123456789, 0)));
		Print("to float", Vector128.ConvertToSingle(Vector128.Create(1u, 4294967295u, 2147483648u, 16777217u)));
		Print("to double", Vector128.ConvertToDouble(Vector128.Create(long.MaxValue, long.MinValue)));
		Print("to double", Vector128.ConvertToDouble(Vector128.Create(9007199254740993L, -1L)));
		Print("to double", Vector128.ConvertToDouble(Vector128.Create(ulong.MaxValue, 9223372036854775808ul)));

		Print("to int", Vector256.ConvertToInt32(Vector256.Create(f1, f2)));
		Print("to int native", Vector256.ConvertToInt32Native(Vector256.Create(f3, f3)));
		Print("to uint", Vector256.ConvertToUInt32(Vector256.Create(f1, f2)));
		Print("to long", Vector256.ConvertToInt64(Vector256.Create(d1, d2)));
		Print("to ulong", Vector256.ConvertToUInt64(Vector256.Create(d1, d2)));
		Print("to float", Vector256.ConvertToSingle(Vector256.Create(1, -1, int.MaxValue, int.MinValue, 16777217, -16777219, 123456789, 0)));
		Print("to float", Vector256.ConvertToSingle(Vector256.Create(1u, 4294967295u, 2147483648u, 16777217u, 0u, 5u, 4294967040u, 4294967168u)));
		Print("to double", Vector256.ConvertToDouble(Vector256.Create(long.MaxValue, long.MinValue, 9007199254740993L, -1L)));
		Print("to double", Vector256.ConvertToDouble(Vector256.Create(ulong.MaxValue, 9223372036854775808ul, 0ul, 18446744073709549568ul)));

		Vector512<float> wideFloats = Vector512.Create(Vector256.Create(f1, f2), Vector256.Create(f3, f1));
		Vector512<double> wideDoubles = Vector512.Create(Vector256.Create(d1, d2), Vector256.Create(d3, d1));
		Print("to int", Vector512.ConvertToInt32(wideFloats));
		Print("to int native", Vector512.ConvertToInt32Native(Vector512.Create(Vector256.Create(f3, f3), Vector256.Create(f3, f3))));
		Print("to uint", Vector512.ConvertToUInt32(wideFloats));
		Print("to long", Vector512.ConvertToInt64(wideDoubles));
		Print("to ulong", Vector512.ConvertToUInt64(wideDoubles));
		Print("to float", Vector512.ConvertToSingle(Vector512.Create(1, -1, int.MaxValue, int.MinValue, 16777217, -16777219, 123456789, 0, 33554433, -33554435, 7, -7, 2147483583, -2147483585, 1000000007, -5)));
		Print("to float", Vector512.ConvertToSingle(Vector512.Create(1u, 4294967295u, 2147483648u, 16777217u, 0u, 5u, 4294967040u, 4294967168u, 33554433u, 2147483776u, 2147483777u, 4294967167u, 3000000000u, 16777219u, 9u, 4294967294u)));
		Print("to double", Vector512.ConvertToDouble(Vector512.Create(long.MaxValue, long.MinValue, 9007199254740993L, -1L, -9007199254740993L, 0L, 4611686018427387905L, 123456789012345678L)));
		Print("to double", Vector512.ConvertToDouble(Vector512.Create(ulong.MaxValue, 9223372036854775808ul, 0ul, 18446744073709549568ul, 9007199254740993ul, 9223372036854777857ul, 1ul, 18446744073709550592ul)));

		float[] floats = { 1.9f, -1.9f, 3e9f, float.NaN, -3e9f, 0.5f, 2147483520f, float.NegativeInfinity };
		int[] ints = new int[8];
		for (int i = 0; i < 8; i += Vector<float>.Count) Vector.ConvertToInt32(new Vector<float>(floats, i)).CopyTo(ints, i);
		Print("to int", ints);
		for (int i = 0; i < 8; i += Vector<int>.Count) Vector.ConvertToSingle(new Vector<int>(ints, i)).CopyTo(floats, i);
		Print("to float", floats);

		// the same bits as another type
		Vector128<float> one = Vector128.Create(1f, -2f, 0.1f, float.PositiveInfinity);
		Print("as int", one.AsInt32());
		Print("as uint", one.AsUInt32());
		Print("as byte", one.AsByte());
		Print("as sbyte", one.AsSByte());
		Print("as short", one.AsInt16());
		Print("as ushort", one.AsUInt16());
		Print("as long", one.AsInt64());
		Print("as ulong", one.As<float, ulong>());
		Print("as double", one.AsDouble());
		Print("as float", one.AsInt32().AsSingle());
		Print("as int", Vector256.Create(one, one).AsInt32());
		Print("as double", Vector256.Create(one, one).AsDouble());
		Print("as byte", Vector256.Create(1.5, -1.5, 2.0, 0.0).AsByte());
		Vector512<float> wideOne = Vector512.Create(Vector256.Create(one, -one), Vector256.Create(one + one, one));
		Print("as int", wideOne.AsInt32());
		Print("as uint", wideOne.AsUInt32());
		Print("as short", wideOne.AsInt16());
		Print("as ushort", wideOne.AsUInt16());
		Print("as sbyte", wideOne.AsSByte());
		Print("as long", wideOne.AsInt64());
		Print("as ulong", wideOne.As<float, ulong>());
		Print("as double", wideOne.AsDouble());
		Print("as float", wideOne.AsInt32().AsSingle());
		Print("as byte", Vector512.Create(1.5, -1.5, 2.0, 0.0, 1e300, -1e-300, 0.1, 3.0).AsByte());

		// Vector<T> is never wider than 256 bits: it is the lower part of a 512 bit vector
		Vector512<int> numbers = Vector512.Create(11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26);
		Vector<int> part = numbers.AsVector();
		Vector512<int> widened = new Vector<int>(7).AsVector512();
		Console.WriteLine("as vector " + part[0].ToString() + " " + Bool(part[Vector<int>.Count - 1] == 10 + Vector<int>.Count) + " " + widened.GetElement(0).ToString()
			+ " " + widened.GetElement(Vector<int>.Count - 1).ToString() + " " + widened.GetElement(8).ToString() + " " + widened.GetElement(15).ToString()
			+ " " + Bool(part.AsVector512().GetLower().GetLower() == numbers.GetLower().GetLower()));
		Console.WriteLine("as int " + Vector.AsVectorInt32(new Vector<float>(-2f))[0].ToString() + " " + Vector.AsVectorByte(new Vector<int>(0x01020304))[1].ToString()
			+ " " + Vector.AsVectorDouble(new Vector<long>(0x3FF8000000000000L))[0].ToString() + " " + new Vector<float>(1f).As<float, uint>()[0].ToString());
	}

	private static void TestCreation()
	{
		Console.WriteLine("---- creation ----");
		Print("sbyte", Vector128.Create((sbyte)-1, 2, -3, 4, -5, 6, -7, 8, -9, 10, -11, 12, -13, 14, -15, 16));
		Print("byte", Vector128.Create((byte)255, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16));
		Print("short", Vector128.Create((short)-1, 2, -3, 4, -5, 6, -7, 32767));
		Print("ushort", Vector128.Create((ushort)65535, 2, 3, 4, 5, 6, 7, 8));
		Print("int", Vector128.Create(-1, 2, -3, int.MaxValue));
		Print("uint", Vector128.Create(1u, 2u, 3u, uint.MaxValue));
		Print("long", Vector128.Create(-1L, long.MaxValue));
		Print("ulong", Vector128.Create(1ul, ulong.MaxValue));
		Print("float", Vector128.Create(1.5f, -2.5f, 3.25f, 1e-10f));
		Print("double", Vector128.Create(1.5, -1e300));
		Print("sbyte", Vector256.Create((sbyte)-1, 2, -3, 4, -5, 6, -7, 8, -9, 10, -11, 12, -13, 14, -15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32));
		Print("byte", Vector256.Create((byte)255, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32));
		Print("short", Vector256.Create((short)-1, 2, -3, 4, -5, 6, -7, 32767, 9, 10, 11, 12, 13, 14, 15, -32768));
		Print("ushort", Vector256.Create((ushort)65535, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16));
		Print("int", Vector256.Create(-1, 2, -3, int.MaxValue, 5, 6, 7, int.MinValue));
		Print("uint", Vector256.Create(1u, 2u, 3u, uint.MaxValue, 5u, 6u, 7u, 8u));
		Print("long", Vector256.Create(-1L, long.MaxValue, 3L, long.MinValue));
		Print("ulong", Vector256.Create(1ul, ulong.MaxValue, 3ul, 4ul));
		Print("float", Vector256.Create(1.5f, -2.5f, 3.25f, 1e-10f, 5f, 6f, 7f, 8f));
		Print("double", Vector256.Create(1.5, -1e300, 3.0, 4.0));
		Print("all", Vector128.Create((byte)7)); Print("all", Vector128.Create((short)-7)); Print("all", Vector128.Create(7u));
		Print("all", Vector128.Create(-7L)); Print("all", Vector128.Create(0.7f)); Print("all", Vector128.Create(-0.7));
		Print("all", Vector256.Create((sbyte)-7)); Print("all", Vector256.Create((ushort)7)); Print("all", Vector256.Create(-7));
		Print("all", Vector256.Create(7ul)); Print("all", Vector256.Create(0.7f)); Print("all", Vector256.Create(-0.7));
		Print("sbyte", Vector512.Create((sbyte)-1, 2, -3, 4, -5, 6, -7, 8, -9, 10, -11, 12, -13, 14, -15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32,
			-33, 34, -35, 36, -37, 38, -39, 40, -41, 42, -43, 44, -45, 46, -47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, -128));
		Print("byte", Vector512.Create((byte)255, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32,
			133, 134, 135, 136, 137, 138, 139, 140, 141, 142, 143, 144, 145, 146, 147, 148, 149, 150, 151, 152, 153, 154, 155, 156, 157, 158, 159, 160, 161, 162, 163, 0));
		Print("short", Vector512.Create((short)-1, 2, -3, 4, -5, 6, -7, 32767, 9, 10, 11, 12, 13, 14, 15, -32768, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, -32));
		Print("ushort", Vector512.Create((ushort)65535, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32768));
		Print("int", Vector512.Create(-1, 2, -3, int.MaxValue, 5, 6, 7, int.MinValue, 9, 10, 11, 12, 13, 14, 15, -16));
		Print("uint", Vector512.Create(1u, 2u, 3u, uint.MaxValue, 5u, 6u, 7u, 8u, 9u, 10u, 11u, 12u, 13u, 14u, 15u, 2147483648u));
		Print("long", Vector512.Create(-1L, long.MaxValue, 3L, long.MinValue, 5L, 6L, 7L, -8L));
		Print("ulong", Vector512.Create(1ul, ulong.MaxValue, 3ul, 4ul, 5ul, 6ul, 7ul, 9223372036854775808ul));
		Print("float", Vector512.Create(1.5f, -2.5f, 3.25f, 1e-10f, 5f, 6f, 7f, 8f, 9f, 10f, 11f, 12f, 13f, 14f, 15f, -16.5f));
		Print("double", Vector512.Create(1.5, -1e300, 3.0, 4.0, 5.0, 6.0, 7.0, -8.5));
		Print("all", Vector512.Create((sbyte)-7)); Print("all", Vector512.Create((byte)7)); Print("all", Vector512.Create((short)-7)); Print("all", Vector512.Create((ushort)7));
		Print("all", Vector512.Create(-7)); Print("all", Vector512.Create(7u)); Print("all", Vector512.Create(-7L)); Print("all", Vector512.Create(7ul));
		Print("all", Vector512.Create(0.7f)); Print("all", Vector512.Create(-0.7));

		// halves
		Vector128<int> low = Vector128.Create(1, 2, 3, 4);
		Vector128<int> high = Vector128.Create(5, 6, 7, 8);
		Vector256<int> both = Vector256.Create(low, high);
		Print("halves", both);
		Print("lower", both.GetLower());
		Print("upper", both.GetUpper());
		Print("with lower", both.WithLower(high));
		Print("with upper", both.WithUpper(low));
		Print("widened", high.ToVector256());
		Print("halves", Vector256.Create(Vector128.Create(1.5, 2.5), Vector128.Create(3.5, 4.5)));
		Print("halves", Vector256.Create(Vector128.Create((byte)1), Vector128.Create((byte)2)));
		Vector512<int> all = Vector512.Create(both, Vector256.Create(high, low));
		Print("halves", all);
		Print("lower", all.GetLower());
		Print("upper", all.GetUpper());
		Print("with lower", all.WithLower(all.GetUpper()));
		Print("with upper", all.WithUpper(all.GetLower()));
		Print("widened", both.ToVector512());
		Print("halves", Vector512.Create(Vector256.Create(1.5, 2.5, 3.5, 4.5), Vector256.Create(5.5, 6.5, 7.5, 8.5)));
		Print("halves", Vector512.Create(Vector256.Create(1.5f), Vector256.Create(2.5f)));
		Print("halves", Vector512.Create(Vector256.Create((short)1), Vector256.Create((short)2)));
		Print("halves", Vector512.Create(Vector256.Create(1ul), Vector256.Create(2ul)));

		// pointers
		int[] storage = new int[16];
		for (int i = 0; i < 16; i++) storage[i] = i * i;
		fixed (int* memory = storage)
		{
			Print("load", Vector128.Load(memory + 1));
			Print("load", Vector256.Load(memory + 3));
			Print("load", Vector128.Load((byte*)memory + 3));
			(Vector128.Load(memory) + Vector128.Create(1000)).Store(memory + 2);
			(Vector256.Load(memory + 1) * Vector256.Create(2)).Store(memory + 4);
			Print("store", storage);
			for (int i = 0; i < 16; i += Vector<int>.Count) (Vector.Load(memory + i) + Vector<int>.One).Store(memory + i);
			Print("store", storage);
		}

		long[] wide = new long[20];
		for (int i = 0; i < 20; i++) wide[i] = i * 1000000007L;
		fixed (long* memory = wide)
		{
			Print("load", Vector512.Load(memory + 1));
			Print("load", Vector512.Load(memory + 12));
			Print("load", Vector512.Load((short*)memory + 5));
			(Vector512.Load(memory + 2) - Vector512.Create(5L)).Store(memory + 9);
			(Vector512.Load(memory) * Vector512.Create(-3L)).Store(memory + 4);
			Print("store", wide);
		}
	}

	private static void TestShuffle()
	{
		Console.WriteLine("---- shuffle ----");
		Print("byte", Vector128.Shuffle(Vector128.Create((byte)10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25), Vector128.Create((byte)15, 14, 0, 0, 1, 16, 255, 7, 8, 128, 3, 3, 3, 12, 13, 31)));
		Print("sbyte", Vector128.Shuffle(Vector128.Create((sbyte)-10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25), Vector128.Create((sbyte)15, 14, 0, 0, 1, 16, -1, 7, 8, -128, 3, 3, 3, 12, 13, 31)));
		Print("short", Vector128.Shuffle(Vector128.Create((short)10, 11, 12, 13, 14, 15, 16, -17), Vector128.Create((short)7, 6, 0, 8, -1, 3, 3, 1)));
		Print("ushort", Vector128.Shuffle(Vector128.Create((ushort)10, 11, 12, 13, 14, 15, 16, 17), Vector128.Create((ushort)7, 6, 0, 8, 65535, 3, 3, 1)));
		Print("int", Vector128.Shuffle(Vector128.Create(10, 20, 30, 40), Vector128.Create(3, 0, 7, 1)));
		Print("uint", Vector128.Shuffle(Vector128.Create(10u, 20u, 30u, 40u), Vector128.Create(2u, 2u, 4u, 0u)));
		Print("float", Vector128.Shuffle(Vector128.Create(1.5f, 2.5f, 3.5f, 4.5f), Vector128.Create(3, 3, -1, 0)));
		Print("long", Vector128.Shuffle(Vector128.Create(10L, 20L), Vector128.Create(1L, 2L)));
		Print("ulong", Vector128.Shuffle(Vector128.Create(10ul, 20ul), Vector128.Create(1ul, 0ul)));
		Print("double", Vector128.Shuffle(Vector128.Create(1.5, 2.5), Vector128.Create(1L, 1L)));
		Print("int", Vector256.Shuffle(Vector256.Create(10, 20, 30, 40, 50, 60, 70, 80), Vector256.Create(7, 0, 8, 1, 6, 5, -1, 4)));
		Print("float", Vector256.Shuffle(Vector256.Create(1.5f, 2.5f, 3.5f, 4.5f, 5.5f, 6.5f, 7.5f, 8.5f), Vector256.Create(7, 6, 5, 4, 3, 2, 1, 0)));
		Print("double", Vector256.Shuffle(Vector256.Create(1.5, 2.5, 3.5, 4.5), Vector256.Create(3L, 0L, 4L, 2L)));
		Print("byte", Vector256.Shuffle(Vector256.Create((byte)1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32),
			Vector256.Create((byte)31, 30, 29, 28, 27, 26, 25, 24, 23, 22, 21, 20, 19, 18, 17, 16, 15, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 32)));
		Print("int", Vector512.Shuffle(Vector512.Create(10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, 130, 140, 150, 160), Vector512.Create(15, 0, 16, 1, 14, 5, -1, 4, 8, 8, 9, 31, 3, 12, 7, 2)));
		Print("uint", Vector512.Shuffle(Vector512.Create(10u, 20u, 30u, 40u, 50u, 60u, 70u, 80u, 90u, 100u, 110u, 120u, 130u, 140u, 150u, 160u), Vector512.Create(15u, 14u, 13u, 12u, 11u, 10u, 9u, 8u, 7u, 6u, 5u, 4u, 3u, 2u, 1u, 4294967295u)));
		Print("float", Vector512.Shuffle(Vector512.Create(1.5f, 2.5f, 3.5f, 4.5f, 5.5f, 6.5f, 7.5f, 8.5f, 9.5f, 10.5f, 11.5f, 12.5f, 13.5f, 14.5f, 15.5f, 16.5f), Vector512.Create(15, 14, 13, 12, 11, 10, 9, 8, 0, 0, 16, 1, 2, 3, -5, 7)));
		Print("long", Vector512.Shuffle(Vector512.Create(10L, 20L, 30L, 40L, 50L, 60L, 70L, 80L), Vector512.Create(7L, 0L, 8L, 2L, -1L, 5L, 5L, 1L)));
		Print("double", Vector512.Shuffle(Vector512.Create(1.5, 2.5, 3.5, 4.5, 5.5, 6.5, 7.5, 8.5), Vector512.Create(3L, 0L, 4L, 2L, 7L, 9L, 6L, 1L)));
		Print("short", Vector512.Shuffle(Vector512.CreateSequence((short)100, (short)3), Vector512.CreateSequence((short)31, (short)-1)));
		Print("byte", Vector512.Shuffle(Vector512.CreateSequence((byte)1, (byte)2), Vector512.CreateSequence((byte)66, (byte)255)));
	}

	/// <summary>What .NET does with floating point numbers where the instructions of CPUs differ.</summary>
	private static void TestFloatingPoint()
	{
		Console.WriteLine("---- floating point ----");

		// the order in which the elements are added shows in the rounding
		Console.WriteLine("sum " + Vector128.Sum(Vector128.Create(1e8f, 1f, -1e8f, 1f)).ToString() + " " + Vector128.Sum(Vector128.Create(1e8f, -1e8f, 1f, 1f)).ToString()
			+ " " + Vector128.Sum(Vector128.Create(1f, 1e8f, 1f, -1e8f)).ToString() + " " + Vector128.Sum(Vector128.Create(-0f, -0f, -0f, -0f)).ToString());
		Console.WriteLine("sum " + Vector128.Sum(Vector128.Create(1e16, 1.0)).ToString() + " " + Vector128.Sum(Vector128.Create(0.1, 0.2)).ToString());
		Console.WriteLine("sum " + Vector256.Sum(Vector256.Create(1e8f, 1f, -1e8f, 1f, 3f, 5f, 7f, 11f)).ToString() + " " + Vector256.Sum(Vector256.Create(1e8f, 1f, 3f, 5f, -1e8f, 1f, 7f, 11f)).ToString()
			+ " " + Vector256.Sum(Vector256.Create(1e8f, 3f, 1f, 5f, 7f, 11f, -1e8f, 1f)).ToString());
		Console.WriteLine("sum " + Vector256.Sum(Vector256.Create(1e16, 1.0, -1e16, 1.0)).ToString() + " " + Vector256.Sum(Vector256.Create(1e16, -1e16, 1.0, 1.0)).ToString());
		Console.WriteLine("dot " + Vector128.Dot(Vector128.Create(1e8f, 1f, -1e8f, 1f), Vector128<float>.One).ToString()
			+ " " + Vector128.Dot(Vector128.Create(0.1f, 0.2f, 0.3f, 0.4f), Vector128.Create(0.5f, 0.6f, 0.7f, 0.8f)).ToString()
			+ " " + Vector128.Dot(Vector128.Create(0.1, 0.2), Vector128.Create(0.3, 0.7)).ToString());
		Console.WriteLine("dot " + Vector256.Dot(Vector256.Create(1e8f, 1f, 3f, 5f, -1e8f, 1f, 7f, 11f), Vector256<float>.One).ToString()
			+ " " + Vector256.Dot(Vector256.Create(0.1, 0.2, 0.3, 0.4), Vector256.Create(0.5, 0.6, 0.7, 0.8)).ToString());
		Console.WriteLine("sum " + Vector512.Sum(Vector512.Create(1e8f, 1f, -1e8f, 1f, 3f, 5f, 7f, 11f, 1e8f, 2f, 4f, 8f, -1e8f, 16f, 32f, 64f)).ToString()
			+ " " + Vector512.Sum(Vector512.Create(1e8f, 1f, 3f, 5f, 7f, 11f, 13f, 17f, -1e8f, 1f, 3f, 5f, 7f, 11f, 13f, 17f)).ToString()
			+ " " + Vector512.Sum(Vector512.Create(0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1.1f, 1.2f, 1.3f, 1.4f, 1.5f, 1.6f, 1.7f)).ToString());
		Console.WriteLine("sum " + Vector512.Sum(Vector512.Create(1e16, 1.0, -1e16, 1.0, 1e16, 3.0, 5.0, -1e16)).ToString()
			+ " " + Vector512.Sum(Vector512.Create(1e16, 1.0, 1.0, 1.0, -1e16, 1.0, 1.0, 1.0)).ToString()
			+ " " + Vector512.Sum(Vector512.Create(0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8)).ToString());
		Console.WriteLine("dot " + Vector512.Dot(Vector512.Create(1e8f, 1f, 3f, 5f, 7f, 11f, 13f, 17f, -1e8f, 1f, 3f, 5f, 7f, 11f, 13f, 17f), Vector512<float>.One).ToString()
			+ " " + Vector512.Dot(Vector512.Create(0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8), Vector512.Create(0.9, 1.1, 1.2, 1.3, 1.4, 1.5, 1.6, 1.7)).ToString());

		// NaN and the two zeros
		Vector128<float> x = Vector128.Create(float.NaN, 1f, -0f, 0f);
		Vector128<float> y = Vector128.Create(1f, float.NaN, 0f, -0f);
		Print("max", Vector128.Max(x, y));
		Print("min", Vector128.Min(x, y));
		Print("max native", Vector128.MaxNative(x, y));
		Print("min native", Vector128.MinNative(x, y));
		Print("max", Vector256.Max(Vector256.Create(x, y), Vector256.Create(y, x)));
		Print("min", Vector256.Min(Vector256.Create(x, y), Vector256.Create(y, x)));
		Print("max native", Vector256.MaxNative(Vector256.Create(x, y), Vector256.Create(y, x)));
		Print("min native", Vector256.MinNative(Vector256.Create(x, y), Vector256.Create(y, x)));
		Vector512<float> wx = Vector512.Create(Vector256.Create(x, y), Vector256.Create(y, x));
		Vector512<float> wy = Vector512.Create(Vector256.Create(y, x), Vector256.Create(y, y));
		Print("max", Vector512.Max(wx, wy));
		Print("min", Vector512.Min(wx, wy));
		Print("max native", Vector512.MaxNative(wx, wy));
		Print("min native", Vector512.MinNative(wx, wy));
		Print("==", Vector512.Equals(wx, wy).AsInt32());
		Print("<=", Vector512.LessThanOrEqual(wx, wy).AsInt32());
		Print("is nan", Vector512.IsNaN(wx).AsInt32());
		Print("is negative", Vector512.IsNegative(wx).AsInt32());
		Print("abs", Vector512.Abs(-wx));
		Print("sqrt", Vector512.Sqrt(Vector512.Create(2.0, 0.25, 1e300, 1e-300, -0.0, -1.0, double.PositiveInfinity, double.NaN)));
		Vector128<double> dx = Vector128.Create(double.NaN, -0.0);
		Vector128<double> dy = Vector128.Create(-1.0, 0.0);
		Print("max", Vector128.Max(dx, dy)); Print("max", Vector128.Max(dy, dx));
		Print("min", Vector128.Min(dx, dy)); Print("min", Vector128.Min(dy, dx));
		Print("==", Vector128.Equals(x, x).AsInt32());
		Print("<", Vector128.LessThan(x, y).AsInt32());
		Print(">=", Vector128.GreaterThanOrEqual(x, y).AsInt32());
		Print("<=", Vector128.LessThanOrEqual(y, x).AsInt32());
		Print("is nan", Vector128.IsNaN(x).AsInt32());
		Print("is negative", Vector128.IsNegative(x).AsInt32());
		Print("abs", Vector128.Abs(Vector128.Create(-0f, -1.5f, float.NegativeInfinity, 2f)));
		Print("negate", -Vector128.Create(-0f, 0f, float.NegativeInfinity, 2f));
		Print("sqrt", Vector128.Sqrt(Vector128.Create(2f, 0.25f, -0f, -1f)));
		Print("sqrt", Vector256.Sqrt(Vector256.Create(2.0, 0.25, 1e300, 1e-300)));
		Print("divide", Vector128.Create(1f, -1f, 0f, 3f) / Vector128.Create(0f, 0f, 0f, 7f));
		Console.WriteLine("equality " + Bool(Vector128.Create(float.NaN).Equals(Vector128.Create(float.NaN))) + Bool(Vector128.Create(float.NaN) == Vector128.Create(float.NaN))
			+ Bool(Vector128.Create(0f).Equals(Vector128.Create(-0f))) + Bool(Vector128.Create(0f) == Vector128.Create(-0f)));

		// masks of comparisons select by bit
		Vector<float> a = new Vector<float>(3f);
		Vector<float> b = new Vector<float>(4f);
		Vector<int> mask = Vector.LessThan(a, b);
		Console.WriteLine("mask " + mask[0].ToString() + " " + Vector.GreaterThan(a, b)[0].ToString() + " " + Vector.Equals(new Vector<double>(1.0), new Vector<double>(1.0))[0].ToString()
			+ " " + Vector.ConditionalSelect(mask, a, b)[0].ToString() + " " + Vector.ConditionalSelect(Vector.GreaterThanOrEqual(new Vector<double>(1.0), new Vector<double>(2.0)), new Vector<double>(5.0), new Vector<double>(6.0))[0].ToString()
			+ " " + Vector.LessThanOrEqual(new Vector<int>(5), new Vector<int>(5))[0].ToString() + " " + Vector.GreaterThan(new Vector<long>(5), new Vector<long>(5))[0].ToString());
	}

	/// <summary>Code the way programs use vectors: loops over arrays with a scalar loop for what is left.</summary>
	private static void TestLoops()
	{
		Console.WriteLine("---- loops ----");
		const int length = 1003;
		int[] values = new int[length];
		float[] floats = new float[length];
		byte[] bytes = new byte[length];
		for (int i = 0; i < length; i++)
		{
			values[i] = Next() - 16384;
			floats[i] = (Next() % 257 - 128) * 0.125f;
			bytes[i] = (byte)Next();
		}

		// sum, minimum and maximum
		Vector<int> sum = Vector<int>.Zero;
		Vector<int> minimum = new Vector<int>(int.MaxValue);
		Vector<int> maximum = new Vector<int>(int.MinValue);
		int index = 0;
		for (; index <= length - Vector<int>.Count; index += Vector<int>.Count)
		{
			Vector<int> value = new Vector<int>(values, index);
			sum += value;
			minimum = Vector.Min(minimum, value);
			maximum = Vector.Max(maximum, value);
		}
		int total = Vector.Sum(sum);
		int smallest = int.MaxValue;
		int largest = int.MinValue;
		for (int i = 0; i < Vector<int>.Count; i++)
		{
			if (minimum[i] < smallest) smallest = minimum[i];
			if (maximum[i] > largest) largest = maximum[i];
		}
		for (; index < length; index++)
		{
			total += values[index];
			if (values[index] < smallest) smallest = values[index];
			if (values[index] > largest) largest = values[index];
		}
		Console.WriteLine("sum " + total.ToString() + ", minimum " + smallest.ToString() + ", maximum " + largest.ToString());

		// y = a * x + y on floats whose products and sums are exact
		float[] result = new float[length];
		Vector<float> factor = new Vector<float>(0.5f);
		index = 0;
		for (; index <= length - Vector<float>.Count; index += Vector<float>.Count)
		{
			(factor * new Vector<float>(floats, index) + Vector.ConvertToSingle(new Vector<int>(values, index))).CopyTo(result, index);
		}
		for (; index < length; index++) result[index] = 0.5f * floats[index] + values[index];
		double check = 0;
		for (int i = 0; i < length; i++) check += result[i] * (i % 7 + 1);
		Console.WriteLine("saxpy " + check.ToString() + " " + result[0].ToString() + " " + result[length - 1].ToString());

		// count the bytes above a threshold: comparisons give -1, so subtracting counts
		Vector128<byte> threshold = Vector128.Create((byte)200);
		Vector128<byte> zero = Vector128<byte>.Zero;
		int above = 0;
		index = 0;
		for (; index <= length - 16; index += 16)
		{
			above += Vector128.Sum(zero - Vector128.GreaterThan(Vector128.Create(bytes, index), threshold));
		}
		for (; index < length; index++)
		{
			if (bytes[index] > 200) above++;
		}
		Console.WriteLine("above " + above.ToString());

		// find the first byte with a value
		int found = -1;
		Vector256<byte> wanted = Vector256.Create(bytes[length - 20]);
		index = 0;
		for (; index <= length - 32 && found < 0; index += 32)
		{
			uint matches = Vector256.Equals(Vector256.Create(bytes, index), wanted).ExtractMostSignificantBits();
			if (matches != 0)
			{
				int bit = 0;
				while ((matches & 1) == 0) { matches >>= 1; bit++; }
				found = index + bit;
			}
		}
		for (; index < length && found < 0; index++)
		{
			if (bytes[index] == bytes[length - 20]) found = index;
		}
		Console.WriteLine("found " + bytes[length - 20].ToString() + " at " + found.ToString());

		// dot product of longs
		long dot = 0;
		index = 0;
		for (; index <= length - Vector256<long>.Count; index += Vector256<long>.Count)
		{
			Vector256<long> left = Vector256.Create((long)values[index], values[index + 1], values[index + 2], values[index + 3]);
			Vector256<long> right = Vector256.Create((long)bytes[index], bytes[index + 1], bytes[index + 2], bytes[index + 3]);
			dot += Vector256.Dot(left, right);
		}
		for (; index < length; index++) dot += (long)values[index] * bytes[index];
		Console.WriteLine("dot " + dot.ToString());

		// 512 bit vectors: clamp, scale and sum up floats, 16 at a time
		Vector512<float> low = Vector512.Create(-4f);
		Vector512<float> high = Vector512.Create(6.5f);
		Vector512<float> sums = Vector512<float>.Zero;
		index = 0;
		for (; index <= length - Vector512<float>.Count; index += Vector512<float>.Count)
		{
			sums += Vector512.Clamp(Vector512.Create(floats, index), low, high) * 0.5f;
		}
		float clamped = Vector512.Sum(sums);
		for (; index < length; index++) clamped += (floats[index] < -4f ? -4f : floats[index] > 6.5f ? 6.5f : floats[index]) * 0.5f;
		Console.WriteLine("clamped " + clamped.ToString());

		// the last byte with a value, 64 at a time: one bit per byte in a 64 bit mask
		int last = -1;
		Vector512<byte> target = Vector512.Create(bytes[17]);
		index = length - 64;
		for (; index >= 0 && last < 0; index -= 64)
		{
			ulong matches = Vector512.Equals(Vector512.Create(bytes, index), target).ExtractMostSignificantBits();
			if (matches != 0)
			{
				int bit = 63;
				while ((matches >> bit) == 0) bit--;
				last = index + bit;
			}
		}
		for (index += 63; index >= 0 && last < 0; index--)
		{
			if (bytes[index] == bytes[17]) last = index;
		}
		Console.WriteLine("last " + bytes[17].ToString() + " at " + last.ToString());

		// widening sum of shorts held in ints, with a count of the negative ones
		Vector512<int> total512 = Vector512<int>.Zero;
		Vector512<int> negatives = Vector512<int>.Zero;
		index = 0;
		for (; index <= length - Vector512<int>.Count; index += Vector512<int>.Count)
		{
			Vector512<int> value = Vector512.Create(values, index);
			total512 += value << 1;
			negatives -= Vector512.LessThan(value, Vector512<int>.Zero);
		}
		int doubled = Vector512.Sum(total512);
		int negative = Vector512.Sum(negatives);
		for (; index < length; index++)
		{
			doubled += values[index] << 1;
			if (values[index] < 0) negative++;
		}
		Console.WriteLine("doubled " + doubled.ToString() + ", negative " + negative.ToString());
	}

	private static void TestUnsupportedTypes()
	{
		Console.WriteLine("---- element types without vectors ----");
		Console.WriteLine("supported " + Bool(Vector128<bool>.IsSupported) + Bool(Vector256<char>.IsSupported) + Bool(Vector<Guard>.IsSupported) + Bool(Vector128<float>.IsSupported)
			+ Bool(Vector512<char>.IsSupported) + Bool(Vector512<Guard>.IsSupported) + Bool(Vector512<double>.IsSupported));
		try { Console.WriteLine(Vector512<bool>.Count.ToString()); }
		catch (NotSupportedException) { Console.WriteLine("Count: NotSupportedException"); }
		try { Console.WriteLine(Vector512.Create(new Guard { Value = 1 }).ToString()); }
		catch (NotSupportedException) { Console.WriteLine("Create: NotSupportedException"); }
		try { Console.WriteLine(Vector128<bool>.Count.ToString()); }
		catch (NotSupportedException) { Console.WriteLine("Count: NotSupportedException"); }
		try { Console.WriteLine(Vector<char>.Count.ToString()); }
		catch (NotSupportedException) { Console.WriteLine("Count: NotSupportedException"); }
		try { Console.WriteLine(Vector256.Create(new Guard { Value = 1 }).ToString()); }
		catch (NotSupportedException) { Console.WriteLine("Create: NotSupportedException"); }
	}

	private struct Guard
	{
		public int Value;
	}

	private static int Main()
	{
		{
			sbyte[] x = new sbyte[72], y = new sbyte[72], d = new sbyte[72], p = new sbyte[72];
			for (int i = 0; i < 72; i++)
			{
				x[i] = (sbyte)Bits();
				y[i] = i % 3 == 0 ? x[i] : (sbyte)Bits();
				d[i] = (sbyte)(Next() % 7 + 1);
				p[i] = (sbyte)(Bits() & 0x7F);
			}
			x[0] = sbyte.MinValue; x[1] = sbyte.MaxValue; x[2] = -1; x[3] = 0; x[5] = 1;
			y[1] = sbyte.MaxValue; y[2] = 0; y[3] = sbyte.MinValue; y[4] = 1;
			TestVector128("sbyte", x, y, d, p);
			TestVector256("sbyte", x, y, d, p);
			TestVector512("sbyte", x, y, d, p);
			TestVector("sbyte", x, y, d, p);
		}
		{
			byte[] x = new byte[72], y = new byte[72], d = new byte[72], p = new byte[72];
			for (int i = 0; i < 72; i++)
			{
				x[i] = (byte)Bits();
				y[i] = i % 3 == 0 ? x[i] : (byte)Bits();
				d[i] = (byte)(Next() % 7 + 1);
				p[i] = (byte)(Bits() & 0x7F);
			}
			x[0] = byte.MinValue; x[1] = byte.MaxValue; x[2] = unchecked((byte)-1); x[3] = 0; x[5] = 1;
			y[1] = byte.MaxValue; y[2] = 0; y[3] = byte.MinValue; y[4] = 1;
			TestVector128("byte", x, y, d, p);
			TestVector256("byte", x, y, d, p);
			TestVector512("byte", x, y, d, p);
			TestVector("byte", x, y, d, p);
		}
		{
			short[] x = new short[72], y = new short[72], d = new short[72], p = new short[72];
			for (int i = 0; i < 72; i++)
			{
				x[i] = (short)Bits();
				y[i] = i % 3 == 0 ? x[i] : (short)Bits();
				d[i] = (short)(Next() % 7 + 1);
				p[i] = (short)(Bits() & 0x7FFF);
			}
			x[0] = short.MinValue; x[1] = short.MaxValue; x[2] = -1; x[3] = 0; x[5] = 1;
			y[1] = short.MaxValue; y[2] = 0; y[3] = short.MinValue; y[4] = 1;
			TestVector128("short", x, y, d, p);
			TestVector256("short", x, y, d, p);
			TestVector512("short", x, y, d, p);
			TestVector("short", x, y, d, p);
		}
		{
			ushort[] x = new ushort[72], y = new ushort[72], d = new ushort[72], p = new ushort[72];
			for (int i = 0; i < 72; i++)
			{
				x[i] = (ushort)Bits();
				y[i] = i % 3 == 0 ? x[i] : (ushort)Bits();
				d[i] = (ushort)(Next() % 7 + 1);
				p[i] = (ushort)(Bits() & 0x7FFF);
			}
			x[0] = ushort.MinValue; x[1] = ushort.MaxValue; x[2] = unchecked((ushort)-1); x[3] = 0; x[5] = 1;
			y[1] = ushort.MaxValue; y[2] = 0; y[3] = ushort.MinValue; y[4] = 1;
			TestVector128("ushort", x, y, d, p);
			TestVector256("ushort", x, y, d, p);
			TestVector512("ushort", x, y, d, p);
			TestVector("ushort", x, y, d, p);
		}
		{
			int[] x = new int[72], y = new int[72], d = new int[72], p = new int[72];
			for (int i = 0; i < 72; i++)
			{
				x[i] = (int)Bits();
				y[i] = i % 3 == 0 ? x[i] : (int)Bits();
				d[i] = (int)(Next() % 7 + 1);
				p[i] = (int)(Bits() & 0x7FFFFFFF);
			}
			x[0] = int.MinValue; x[1] = int.MaxValue; x[2] = -1; x[3] = 0; x[5] = 1;
			y[1] = int.MaxValue; y[2] = 0; y[3] = int.MinValue; y[4] = 1;
			TestVector128("int", x, y, d, p);
			TestVector256("int", x, y, d, p);
			TestVector512("int", x, y, d, p);
			TestVector("int", x, y, d, p);
		}
		{
			uint[] x = new uint[72], y = new uint[72], d = new uint[72], p = new uint[72];
			for (int i = 0; i < 72; i++)
			{
				x[i] = (uint)Bits();
				y[i] = i % 3 == 0 ? x[i] : (uint)Bits();
				d[i] = (uint)(Next() % 7 + 1);
				p[i] = (uint)(Bits() & 0x7FFFFFFF);
			}
			x[0] = uint.MinValue; x[1] = uint.MaxValue; x[2] = unchecked((uint)-1); x[3] = 0; x[5] = 1;
			y[1] = uint.MaxValue; y[2] = 0; y[3] = uint.MinValue; y[4] = 1;
			TestVector128("uint", x, y, d, p);
			TestVector256("uint", x, y, d, p);
			TestVector512("uint", x, y, d, p);
			TestVector("uint", x, y, d, p);
		}
		{
			long[] x = new long[72], y = new long[72], d = new long[72], p = new long[72];
			for (int i = 0; i < 72; i++)
			{
				x[i] = (long)Bits();
				y[i] = i % 3 == 0 ? x[i] : (long)Bits();
				d[i] = (long)(Next() % 7 + 1);
				p[i] = (long)(Bits() & 0xFFFFFFFFFFFFF);
			}
			x[0] = long.MinValue; x[1] = long.MaxValue; x[2] = -1; x[3] = 0; x[5] = 1;
			y[1] = long.MaxValue; y[2] = 0; y[3] = long.MinValue; y[4] = 1;
			TestVector128("long", x, y, d, p);
			TestVector256("long", x, y, d, p);
			TestVector512("long", x, y, d, p);
			TestVector("long", x, y, d, p);
		}
		{
			ulong[] x = new ulong[72], y = new ulong[72], d = new ulong[72], p = new ulong[72];
			for (int i = 0; i < 72; i++)
			{
				x[i] = (ulong)Bits();
				y[i] = i % 3 == 0 ? x[i] : (ulong)Bits();
				d[i] = (ulong)(Next() % 7 + 1);
				p[i] = (ulong)(Bits() & 0xFFFFFFFFFFFFF);
			}
			x[0] = ulong.MinValue; x[1] = ulong.MaxValue; x[2] = unchecked((ulong)-1); x[3] = 0; x[5] = 1;
			y[1] = ulong.MaxValue; y[2] = 0; y[3] = ulong.MinValue; y[4] = 1;
			TestVector128("ulong", x, y, d, p);
			TestVector256("ulong", x, y, d, p);
			TestVector512("ulong", x, y, d, p);
			TestVector("ulong", x, y, d, p);
		}
		{
			float[] x = new float[72], y = new float[72], d = new float[72], p = new float[72];
			for (int i = 0; i < 72; i++)
			{
				x[i] = (Next() % 129 - 64) * 0.25f;
				y[i] = i % 3 == 0 ? x[i] : (Next() % 129 - 64) * 0.25f;
				d[i] = Next() % 7 + 1;
				p[i] = (Next() % 4096) * 0.0625f;
			}
			x[1] = float.NaN; x[2] = -0f; x[3] = float.PositiveInfinity; x[9] = float.NegativeInfinity; x[10] = float.Epsilon; x[11] = float.MaxValue;
			y[0] = float.NaN; y[2] = 0; y[3] = float.PositiveInfinity; y[10] = 0; y[11] = float.MinValue;
			TestVector128("float", x, y, d, p);
			TestVector256("float", x, y, d, p);
			TestVector512("float", x, y, d, p);
			TestVector("float", x, y, d, p);
		}
		{
			double[] x = new double[72], y = new double[72], d = new double[72], p = new double[72];
			for (int i = 0; i < 72; i++)
			{
				x[i] = (Next() % 129 - 64) * 0.25;
				y[i] = i % 3 == 0 ? x[i] : (Next() % 129 - 64) * 0.25;
				d[i] = Next() % 7 + 1;
				p[i] = (Next() % 4096) * 0.0625;
			}
			x[1] = double.NaN; x[2] = -0.0; x[3] = double.PositiveInfinity; x[9] = double.NegativeInfinity; x[10] = double.Epsilon; x[11] = double.MaxValue;
			y[0] = double.NaN; y[2] = 0; y[3] = double.PositiveInfinity; y[10] = 0; y[11] = double.MinValue;
			TestVector128("double", x, y, d, p);
			TestVector256("double", x, y, d, p);
			TestVector512("double", x, y, d, p);
			TestVector("double", x, y, d, p);
		}
		TestCreation();
		TestConversion();
		TestRounding();
		TestShuffle();
		TestFloatingPoint();
		TestLoops();
		TestUnsupportedTypes();
		return 0;
	}
}
