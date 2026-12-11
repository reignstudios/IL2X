using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

/// <summary>
/// Struct locals of many shapes written inside try and read in catch, finally and after it: whole-value writes,
/// copies, writes through ref, direct field writes, by-value passing, returns out of a catch, parameters, nested
/// holders and nested try regions. Every value printed must match .NET.
/// </summary>
internal static unsafe class Program
{
	private delegate void Mutator<T>(ref T value);
	private delegate long Summer<T>(T value);

	private static int Seed;

	private struct Pair { public int A; public int B; }
	private struct ShortPair { public short A; public short B; }
	private struct Tiny { public byte A; }
	private struct WithLong { public int A; public long B; }
	private struct LongInt { public long A; public int B; }
	private struct Big { public long A; public long B; public long C; public long D; }
	private struct Floats { public float X; public float Y; }
	private struct WithDouble { public double D; public byte B; }
	private struct WithRef { public string S; public int N; }
	private struct RefPair { public object A; public object B; }
	private struct NestedPair { public Pair P; public int Z; }
	private struct NestedRef { public WithRef W; public Pair P; }
	[StructLayout(LayoutKind.Sequential, Pack = 1)] private struct Packed1 { public byte Kind; public int Value; public short Len; public long Id; }
	[StructLayout(LayoutKind.Sequential, Pack = 2)] private struct Packed2 { public byte Kind; public int Value; public long Id; }
	[StructLayout(LayoutKind.Explicit)] private struct Odd { [FieldOffset(0)] public byte B; [FieldOffset(1)] public short S; [FieldOffset(2)] public int I; }
	[StructLayout(LayoutKind.Explicit)] private struct ExplicitOuter { [FieldOffset(0)] public int X; [FieldOffset(4)] public Pair P; }
	[StructLayout(LayoutKind.Sequential, Pack = 4)] private struct PackedOuter { public int X; public Pair P; }
	private struct FixedBuf { public fixed int F[3]; public int N; }
	private enum Color : byte { Red = 1, Green = 2, Blue = 3 }
	private struct EnumPair { public Color C; public int N; }
	private struct Empty { }
	private struct Holder<T> { public T Inner; public int Tag; }

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Throw(int k)
	{
		if (k >= 0) throw new InvalidOperationException();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long PassByValue<T>(T value, Summer<T> sum) => sum(value);

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static T ReturnFromCatch<T>(Func<int, T> make, Mutator<T> mutate)
	{
		T s = make(3);
		try
		{
			s = make(6);
			mutate(ref s);
			Throw(Seed);
		}
		catch (InvalidOperationException)
		{
			return s;
		}
		return make(0);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long ParamInTry<T>(T p, Func<int, T> make, Summer<T> sum)
	{
		try
		{
			p = make(8);
			Throw(Seed);
		}
		catch (InvalidOperationException)
		{
			return sum(p);
		}
		return -1;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long NestedTry<T>(Func<int, T> make, Mutator<T> mutate, Summer<T> sum)
	{
		T s = make(1);
		long inner = -1;
		try
		{
			try
			{
				s = make(9);
				Throw(Seed);
			}
			finally
			{
				inner = sum(s);
				mutate(ref s);
			}
		}
		catch (InvalidOperationException)
		{
			return inner * 7 + sum(s);
		}
		return -1;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long HolderInTry<T>(Func<int, T> make, Summer<T> sum)
	{
		Holder<T> h = default;
		try
		{
			h.Inner = make(5);
			h.Tag = 11;
			Throw(Seed);
		}
		catch (InvalidOperationException)
		{
			return sum(h.Inner) * 13 + h.Tag;
		}
		return -1;
	}

	private static void Check<T>(string name, Func<int, T> make, Mutator<T> mutate, Summer<T> sum)
	{
		T s = make(1);
		T copy = default;
		long inCatch = -1, inFinally = -1;
		try
		{
			s = make(2);
			copy = s;
			mutate(ref s);
			Throw(Seed);
			s = make(99);
		}
		catch (InvalidOperationException)
		{
			inCatch = sum(s) * 3 + sum(copy);
			mutate(ref s);
		}
		finally
		{
			inFinally = sum(s);
		}
		long after = sum(s);
		Console.WriteLine(name + " catch " + inCatch + " finally " + inFinally + " after " + after
			+ " byvalue " + PassByValue(s, sum) + " returned " + sum(ReturnFromCatch(make, mutate))
			+ " param " + ParamInTry(make(4), make, sum) + " nested " + NestedTry(make, mutate, sum)
			+ " holder " + HolderInTry(make, sum));
	}

	// ---- direct field writes on try locals (no ref, no whole-value copy) ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FieldsPair(int s)
	{
		Pair p = default;
		NestedPair n = default;
		try
		{
			p.A = s; p.B = s * 2;
			n.P.B = s + 3; n.Z = s + 4;
			n.P.A = p.B;
			Throw(Seed);
		}
		catch (InvalidOperationException) { return p.A + p.B * 10 + n.P.A * 100 + n.P.B * 1000 + n.Z * 10000L; }
		return -1;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FieldsRef(int s)
	{
		WithRef w = default;
		NestedRef n = default;
		try
		{
			w.S = "abc"; w.N = s;
			n.W.S = new string('x', s); n.P.B = s * 5;
			Throw(Seed);
		}
		catch (InvalidOperationException) { return w.S.Length + w.N * 10 + n.W.S.Length * 100 + n.P.B * 1000L; }
		finally { w.N += 1; }
		return -1;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FieldsLayout(int s)
	{
		ExplicitOuter e = default;
		PackedOuter po = default;
		Big b = default;
		WithLong wl = default;
		try
		{
			e.P.B = s; e.X = s + 1;
			po.P.A = s + 2; po.X = s + 3;
			b.C = s * 1000000007L; b.D = 5;
			wl.B = -s; wl.A = s;
			Throw(Seed);
		}
		catch (InvalidOperationException) { return e.P.B + e.X * 10 + po.P.A * 100 + po.X * 1000 + b.C + b.D + wl.A * 3 + wl.B; }
		return -1;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FieldsFixed(int s)
	{
		FixedBuf f = default;
		try
		{
			f.F[0] = s; f.F[2] = s * 3; f.N = 7;
			Throw(Seed);
		}
		catch (InvalidOperationException) { return f.F[0] + f.F[1] * 10 + f.F[2] * 100 + f.N * 1000; }
		return -1;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FieldsPacked(int s)
	{
		Packed1 p = default;
		Packed2 q = default;
		Odd o = default;
		try
		{
			p.Kind = (byte)s; p.Value = s * 3; p.Len = (short)(s + 1); p.Id = s * 1000000007L;
			q.Kind = (byte)(s + 1); q.Value = s * 5; q.Id = -s;
			o.B = 1; o.I = s * 7; o.S = (short)s;
			Throw(Seed);
		}
		catch (InvalidOperationException) { return p.Kind + p.Value + p.Len + p.Id + q.Kind * 10 + q.Value * 100 + q.Id + o.B + o.S * 1000 + o.I; }
		return -1;
	}

	public static int Main()
	{
		Check("Pair", i => new Pair { A = i, B = i * 10 }, (ref Pair v) => v.A += 7, v => v.A + v.B * 3);
		Check("ShortPair", i => new ShortPair { A = (short)i, B = (short)(i * 10) }, (ref ShortPair v) => v.B += 7, v => v.A + v.B * 3);
		Check("Tiny", i => new Tiny { A = (byte)i }, (ref Tiny v) => v.A += 7, v => v.A);
		Check("WithLong", i => new WithLong { A = i, B = i * 10000000000L }, (ref WithLong v) => v.B += 7, v => v.A + v.B);
		Check("LongInt", i => new LongInt { A = i * 10000000000L, B = i }, (ref LongInt v) => v.B += 7, v => v.A + v.B * 3);
		Check("Big", i => new Big { A = i, B = i * 2, C = i * 3, D = i * 4 }, (ref Big v) => v.D += 7, v => v.A + v.B * 3 + v.C * 5 + v.D * 7);
		Check("Floats", i => new Floats { X = i * 0.5f, Y = i }, (ref Floats v) => v.Y += 7, v => (long)(v.X * 4 + v.Y * 100));
		Check("WithDouble", i => new WithDouble { D = i * 0.25, B = (byte)i }, (ref WithDouble v) => v.D += 7, v => (long)(v.D * 8) + v.B);
		Check("WithRef", i => new WithRef { S = new string('a', i), N = i }, (ref WithRef v) => v.S += "zz", v => v.S.Length * 10 + v.N);
		Check("RefPair", i => new RefPair { A = i.ToString(), B = new int[i] }, (ref RefPair v) => v.A = (string)v.A + "q", v => ((string)v.A).Length * 10 + ((int[])v.B).Length);
		Check("NestedPair", i => new NestedPair { P = new Pair { A = i, B = i + 1 }, Z = i * 3 }, (ref NestedPair v) => v.P.B += 7, v => v.P.A + v.P.B * 3 + v.Z * 5);
		Check("NestedRef", i => new NestedRef { W = new WithRef { S = new string('n', i), N = i }, P = new Pair { A = i, B = 2 } }, (ref NestedRef v) => v.P.A += 7, v => v.W.S.Length + v.W.N * 3 + v.P.A * 5 + v.P.B * 7);
		Check("Packed1", i => new Packed1 { Kind = (byte)i, Value = i * 3, Len = (short)(i + 1), Id = i * 1000000007L }, (ref Packed1 v) => v.Value += 7, v => v.Kind + v.Value * 3 + v.Len * 5 + v.Id);
		Check("Packed2", i => new Packed2 { Kind = (byte)i, Value = i * 3, Id = -i }, (ref Packed2 v) => v.Id += 7, v => v.Kind + v.Value * 3 + v.Id * 5);
		Check("Odd", i => { var o = new Odd(); o.I = i * 70000; o.B = (byte)i; return o; }, (ref Odd v) => v.S += 7, v => v.B + v.S * 3L + v.I * 5L);
		Check("ExplicitOuter", i => new ExplicitOuter { X = i, P = new Pair { A = i + 1, B = i + 2 } }, (ref ExplicitOuter v) => v.P.B += 7, v => v.X + v.P.A * 3 + v.P.B * 5);
		Check("PackedOuter", i => new PackedOuter { X = i, P = new Pair { A = i + 1, B = i + 2 } }, (ref PackedOuter v) => v.P.A += 7, v => v.X + v.P.A * 3 + v.P.B * 5);
		Check("FixedBuf", i => { var f = new FixedBuf(); f.F[0] = i; f.F[1] = i * 2; f.F[2] = i * 3; f.N = i; return f; }, (ref FixedBuf v) => v.F[1] += 7, v => v.F[0] + v.F[1] * 3 + v.F[2] * 5 + v.N * 7);
		Check("KeyValuePair", i => new KeyValuePair<int, string>(i, new string('k', i)), (ref KeyValuePair<int, string> v) => v = new KeyValuePair<int, string>(v.Key + 7, v.Value), v => v.Key * 10 + v.Value.Length);
		Check("NullableLong", i => (long?)(i * 1000L), (ref long? v) => v = v.Value + 7, v => v.HasValue ? v.Value : -5);
		Check("ValueTuple", i => (i, new string('t', i)), (ref (int, string) v) => v.Item1 += 7, v => v.Item1 * 10 + v.Item2.Length);
		Check("EnumPair", i => new EnumPair { C = (Color)(i % 3 + 1), N = i }, (ref EnumPair v) => v.N += 7, v => (long)v.C * 100 + v.N);
		Check("Empty", i => new Empty(), (ref Empty v) => { }, v => 42);

		Console.WriteLine("fields pair " + FieldsPair(3));
		Console.WriteLine("fields ref " + FieldsRef(4));
		Console.WriteLine("fields layout " + FieldsLayout(6));
		Console.WriteLine("fields fixed " + FieldsFixed(5));
		Console.WriteLine("fields packed " + FieldsPacked(9));
		return 0;
	}
}
