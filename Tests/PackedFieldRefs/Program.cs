using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

// Fields of structs with a Pack or with explicit offsets lie at addresses that are not a multiple of their
// size. This reaches them in every way that takes the address of the field: compound assignment, 'ref' locals,
// 'ref', 'out' and 'in' arguments, methods called on the field, pointers. A target that reads memory at aligned
// addresses only (asm.js) has to get all of them right.
internal static unsafe class Program
{
	[StructLayout(LayoutKind.Sequential, Pack = 1)] private struct Packed1 { public byte Kind; public int Value; public short Len; public long Id; public double Real; }
	[StructLayout(LayoutKind.Sequential, Pack = 2)] private struct Packed2 { public byte Kind; public int Value; public long Id; }
	[StructLayout(LayoutKind.Sequential, Pack = 4)] private struct Packed4 { public int Kind; public double Real; public long Id; }
	[StructLayout(LayoutKind.Explicit)] private struct Odd { [FieldOffset(0)] public byte B; [FieldOffset(1)] public short S; [FieldOffset(3)] public int I; }
	private sealed class Box { public int Before; public Packed1 P; public int After; }

	private struct Pair
	{
		public int A; public int B;
		public Pair(int a, int b) { A = a; B = b; }
		public void Swap() { int a = A; A = B; B = a; }
		public readonly int Sum() => A + B;
	}
	[StructLayout(LayoutKind.Sequential, Pack = 1)] private struct Outer { public byte Kind; public Pair Inner; public float Scale; public char Letter; }
	[StructLayout(LayoutKind.Sequential, Pack = 1)] private struct Buffered { public byte Kind; public fixed int Data[3]; public byte End; }

	private static int s_seed = 100;
	private static Packed1 s_packed;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Packed1 Make() => new Packed1 { Kind = 1, Value = s_seed, Len = 20, Id = 3000000000L, Real = 1.5 };

	// reads every field the plain way (a copy to a local) so that what is printed is what the struct holds
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static string Show(Packed1 p)
	{
		int kind = p.Kind; int value = p.Value; int len = p.Len; long id = p.Id; double real = p.Real;
		return kind.ToString() + " " + value.ToString() + " " + len.ToString() + " " + id.ToString() + " " + real.ToString();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static string Show(Outer o)
	{
		int kind = o.Kind; Pair inner = o.Inner; float scale = o.Scale; int letter = o.Letter;
		return kind.ToString() + " " + inner.A.ToString() + " " + inner.B.ToString() + " " + scale.ToString() + " " + letter.ToString();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void AddThroughRef(ref Packed1 v) { v.Value += 7; v.Id += 7; v.Len++; v.Real *= 2; }

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Set<T>(ref T target, T value) { target = value; }

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Out(out int value, out long id) { value = 61; id = -62; }

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long Sum(in int value, in long id) => value + id;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Scale(ref Pair pair, ref float scale, int factor) { pair.A *= factor; pair.B *= factor; scale *= factor; }

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int AddAndFail(ref int value, bool fail)
	{
		if (fail) throw new InvalidOperationException("failed");
		value += 1;
		return value;
	}

	private delegate void Change(ref int value, ref long id);

	private static void Halve(ref int value, ref double real) { value /= 2; real /= 2; }

	private interface IChanger { void Change(ref long id, out short len); }
	private class Changer : IChanger
	{
		public virtual void Change(ref long id, out short len) { len = 1; }
		public virtual void Triple(ref int value, in double real) { value = 0; }
	}
	private sealed class Doubler : Changer { public override void Change(ref long id, out short len) { id *= 2; len = (short)(id % 1000); } }
	private sealed class Tripler : Changer { public override void Triple(ref int value, in double real) { value = value * 3 + (int)(real * 100); } }

	private static int Main()
	{
		Packed1 p = Make();
		p.Value = 7; p.Id = -5; p.Real = 0.25;
		Console.WriteLine("assigned: " + Show(p));

		p = Make();
		p.Value += 7; p.Id += 7; p.Len++; p.Real *= 2;
		Console.WriteLine("compound on a local: " + Show(p));

		p = Make();
		AddThroughRef(ref p);
		Console.WriteLine("compound through ref: " + Show(p));

		p = Make();
		ref int value = ref p.Value;
		ref long id = ref p.Id;
		value = 55; id = -1;
		Console.WriteLine("ref locals: " + Show(p) + " | " + value.ToString() + " " + id.ToString());

		p = Make();
		Set(ref p.Value, 77); Set(ref p.Id, 78L); Set(ref p.Real, 7.5); Set(ref p.Len, (short)-3);
		Console.WriteLine("ref arguments: " + Show(p));

		p = Make();
		Out(out p.Value, out p.Id);
		Console.WriteLine("out arguments: " + Show(p) + " | in arguments: " + Sum(in p.Value, in p.Id).ToString());

		p = Make();
		Console.WriteLine("methods on fields: " + p.Value.ToString() + " " + p.Id.ToString() + " " + p.Real.ToString() + " " + p.Len.ToString()
			+ " " + p.Id.CompareTo(3000000000L).ToString() + " " + p.Value.Equals(100).ToString() + " " + p.Value.GetHashCode().ToString());
		Console.WriteLine("concatenation: " + p.Value + " " + p.Id + " " + p.Real + " " + p.Len);
		Console.WriteLine($"interpolation: {p.Value} {p.Id} {p.Real} {p.Len}");

		p = Make();
		int incremented = Interlocked.Increment(ref p.Value);
		long exchanged = Interlocked.Exchange(ref p.Id, 9);
		int compared = Interlocked.CompareExchange(ref p.Value, 500, 101);
		long added = Interlocked.Add(ref p.Id, 5);
		Volatile.Write(ref p.Real, 2.5);
		Console.WriteLine("Interlocked: " + Show(p) + " | " + incremented.ToString() + " " + exchanged.ToString() + " " + compared.ToString() + " " + added.ToString()
			+ " " + Volatile.Read(ref p.Id).ToString() + " " + Volatile.Read(ref p.Real).ToString());

		var array = new Packed1[3];
		array[1] = Make();
		array[1].Value += 7; array[1].Id += 7;
		Set(ref array[1].Real, 4.5);
		Console.WriteLine("array element: " + Show(array[1]) + " | " + array[1].Value.ToString() + " " + array[1].Id.ToString() + " | " + Show(array[0]) + " | " + Show(array[2]));

		Span<Packed1> span = array;
		span[2] = Make();
		span[2].Value -= 1; span[2].Real += 0.5;
		foreach (ref Packed1 element in span) element.Id++;
		Console.WriteLine("span element: " + Show(span[2]) + " | " + Show(array[0]) + " | " + array[1].Id.ToString());

		var box = new Box { Before = 11, P = Make(), After = 22 };
		box.P.Value += 7; box.P.Id += 7; box.P.Real += 1;
		Set(ref box.P.Len, (short)33);
		Console.WriteLine("field of a class: " + Show(box.P) + " | " + box.P.Value.ToString() + " " + box.Before.ToString() + " " + box.After.ToString());

		s_packed = Make();
		s_packed.Value += 7; s_packed.Real /= 4;
		Set(ref s_packed.Id, 12L);
		Console.WriteLine("static field: " + Show(s_packed));

		var q = new Packed2 { Kind = 2, Value = s_seed, Id = 3000000000L };
		q.Value += 7; q.Id += 7;
		Set(ref q.Id, q.Id + 1);
		int qKind = q.Kind; int qValue = q.Value; long qId = q.Id;
		Console.WriteLine("Pack = 2: " + qKind.ToString() + " " + qValue.ToString() + " " + qId.ToString() + " | " + q.Id.ToString());

		var q4 = new Packed4 { Kind = 4, Real = s_seed / 8.0, Id = 3000000000L };
		q4.Real *= 3; q4.Id -= 1; q4.Kind++;
		Set(ref q4.Real, q4.Real + 0.25);
		int q4Kind = q4.Kind; double q4Real = q4.Real; long q4Id = q4.Id;
		Console.WriteLine("Pack = 4: " + q4Kind.ToString() + " " + q4Real.ToString() + " " + q4Id.ToString() + " | " + q4.Real.ToString());

		var o = new Odd { B = 3, S = 1000, I = s_seed * 70000 };
		o.S += 7; o.I += 7;
		Set(ref o.I, o.I + 1);
		int oB = o.B; int oS = o.S; int oI = o.I;
		Console.WriteLine("explicit offsets: " + oB.ToString() + " " + oS.ToString() + " " + oI.ToString() + " | " + o.I.ToString() + " " + o.S.ToString());

		// a struct inside a packed one: its own fields are unaligned with it
		var outer = new Outer { Kind = 5, Scale = 1.5f, Letter = 'a' };
		outer.Inner = new Pair(s_seed, 2);
		outer.Inner.A += 7; outer.Inner.B++; outer.Scale *= 2; outer.Letter++;
		Console.WriteLine("nested struct: " + Show(outer) + " | " + outer.Inner.Sum().ToString());
		outer.Inner.Swap();
		ref Pair inner = ref outer.Inner;
		inner.B += 1000;
		ref int innerA = ref inner.A;
		innerA = -innerA;
		Console.WriteLine("methods and refs of the nested struct: " + Show(outer) + " | " + inner.Sum().ToString());
		Scale(ref outer.Inner, ref outer.Scale, 3);
		Console.WriteLine("nested struct as ref argument: " + Show(outer));

		// pointers made in the same method
		p = Make();
		int* valuePointer = &p.Value;
		*valuePointer += 7; valuePointer[0]++;
		long* idPointer = &p.Id;
		*idPointer -= 3000000000L;
		double* realPointer = &p.Real;
		*realPointer = *realPointer * 4 + idPointer[0];
		Console.WriteLine("pointers: " + Show(p));

		fixed (int* pinned = &box.P.Value) { *pinned += 7; pinned[0]++; }
		fixed (Packed1* element = &array[1])
		{
			double* real = &element->Real;
			*real += element->Kind;
			element->Len += 5;
		}
		Console.WriteLine("fixed: " + Show(box.P) + " | " + Show(array[1]));

		Packed1* stack = stackalloc Packed1[2];
		stack[1] = Make();
		stack[1].Value += 7; stack[1].Id++;
		int* stackValue = &stack[1].Value;
		*stackValue *= 2;
		Console.WriteLine("stackalloc: " + Show(stack[1]));

		var buffered = new Buffered { Kind = 9, End = 8 };
		for (int i = 0; i < 3; ++i) buffered.Data[i] = s_seed * (i + 1);
		buffered.Data[1] += 7;
		int total = 0;
		for (int i = 0; i < 3; ++i) total += buffered.Data[i];
		int bufferedKind = buffered.Kind; int bufferedEnd = buffered.End;
		Console.WriteLine("fixed buffer: " + bufferedKind.ToString() + " " + buffered.Data[0].ToString() + " " + buffered.Data[1].ToString() + " " + buffered.Data[2].ToString()
			+ " " + bufferedEnd.ToString() + " | " + total.ToString());

		// methods that work with the address itself
		p = Make();
		Unsafe.As<int, uint>(ref p.Value) += 4000000000u;
		Unsafe.Add(ref p.Len, 0) = 44;
		bool same = Unsafe.AreSame(ref p.Value, ref Unsafe.AsRef<int>(Unsafe.AsPointer(ref p.Value)));
		nint offset = Unsafe.ByteOffset(ref Unsafe.As<Packed1, byte>(ref p), ref Unsafe.As<long, byte>(ref p.Id));
		Console.WriteLine("Unsafe: " + Show(p) + " | " + same.ToString() + " " + ((int)offset).ToString() + " " + Unsafe.ReadUnaligned<int>(ref Unsafe.As<int, byte>(ref p.Value)).ToString());

		// calls whose method is not known here: a delegate, a function pointer, an interface, a virtual method
		p = Make();
		Change change = (ref int v, ref long i) => { v += 7; i -= 7; };
		change(ref p.Value, ref p.Id);
		Console.WriteLine("delegate: " + Show(p));

		delegate*<ref int, ref double, void> function = &Halve;
		function(ref p.Value, ref p.Real);
		IChanger changer = s_seed > 0 ? new Doubler() : new Changer();
		changer.Change(ref p.Id, out p.Len);
		Changer tripler = s_seed > 0 ? new Tripler() : new Changer();
		tripler.Triple(ref p.Value, in p.Real);
		Console.WriteLine("function pointer, interface and virtual method: " + Show(p));

		p = Make();
		int returned = 0;
		try
		{
			try
			{
				p.Value += 7;
				returned = AddAndFail(ref p.Value, false);
				p.Id += returned;
				AddAndFail(ref p.Value, true);
				p.Id = 0;
			}
			finally
			{
				p.Len += 2;
			}
		}
		catch (InvalidOperationException e)
		{
			p.Real += e.Message.Length;
		}
		Console.WriteLine("try, catch and finally: " + Show(p) + " | " + returned.ToString());

		long sum = 0;
		p = Make();
		for (int i = 0; i < 1000; ++i)
		{
			p.Value += i; p.Real += 0.5;
			sum += Sum(in p.Value, in p.Id);
		}
		Console.WriteLine("loop: " + Show(p) + " | " + sum.ToString());
		return 0;
	}
}
