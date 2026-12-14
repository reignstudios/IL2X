using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

// Features below the usual object model: function pointers (calli), memory on the stack (localloc), checked
// arithmetic, structs with layout information, static abstract interface members, generic virtual methods,
// delegates to methods of value types, typeof / GetType and the names of enum members.

internal interface IShape
{
	static abstract string Kind { get; }
	static abstract int Sides();
	static virtual int Dimensions() => 2;
	int Area();

	// default implementations
	string Label() => "shape of area " + Area();
	int Double() => Area() * 2;
}

internal struct Square : IShape
{
	public int Size;
	public static string Kind => "square";
	public static int Sides() => 4;
	public int Area() => Size * Size;
}

internal struct Segment : IShape
{
	public int Length;
	public static string Kind => "segment";
	public static int Sides() => 1;
	public static int Dimensions() => 1;
	public int Area() => 0;
	public string Label() => "segment of length " + Length;
}

internal interface IAdder<T> where T : IAdder<T>
{
	static abstract T operator +(T left, T right);
	static abstract T Zero { get; }
}

internal struct Money : IAdder<Money>
{
	public int Cents;
	public Money(int cents) { Cents = cents; }
	public static Money operator +(Money left, Money right) => new Money(left.Cents + right.Cents);
	public static Money Zero => new Money(0);
}

internal interface IPart
{
}

internal interface INamedPart : IPart
{
}

internal abstract class PartBase : INamedPart
{
}

internal interface IVisitor
{
	string Visit<T>(T value);
}

internal sealed class NameVisitor : IVisitor
{
	public string Visit<T>(T value) => typeof(T).Name + ":" + value;
}

internal struct CountingVisitor : IVisitor
{
	public int Count;

	public string Visit<T>(T value)
	{
		++Count;
		return "#" + Count;
	}
}

internal abstract class Node
{
	public abstract string Accept<TVisitor>(ref TVisitor visitor) where TVisitor : IVisitor;
	public virtual string Describe<T>(T tag) => "node " + tag;
}

internal class IntNode : Node
{
	public int Value;
	public override string Accept<TVisitor>(ref TVisitor visitor) => visitor.Visit(Value);
}

internal sealed class NamedNode : IntNode
{
	public string Name = "";
	public override string Accept<TVisitor>(ref TVisitor visitor) => visitor.Visit(Name) + "/" + base.Accept(ref visitor);
	public override string Describe<T>(T tag) => "named " + Name + " " + tag;
}

[StructLayout(LayoutKind.Explicit)]
internal struct IntOrFloat
{
	[FieldOffset(0)] public int Int;
	[FieldOffset(0)] public float Float;
	[FieldOffset(0)] public byte Byte0;
	[FieldOffset(3)] public byte Byte3;
}

[StructLayout(LayoutKind.Explicit, Size = 32)]
internal struct Box32
{
	[FieldOffset(0)] public long First;
	[FieldOffset(12)] public int Middle;
	[FieldOffset(16)] public double Last;
}

[StructLayout(LayoutKind.Sequential, Size = 64)]
internal struct Padded
{
	public int A;
	public byte B;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct Packed
{
	public byte Tag;
	public int Value;
	public short Tail;
}

internal struct Buffers
{
	public Padded Padding;
	public IntOrFloat Bits;
	public int After;
}

[Flags]
internal enum Access : byte
{
	None = 0,
	Read = 1,
	Write = 2,
	Execute = 4,
	All = 7
}

internal enum Level : long
{
	Low = -1,
	Normal = 0,
	High = 5000000000
}

internal struct Counter
{
	public int Value;
	public int Next() => ++Value;
	public override string ToString() => "counter " + Value;
}

internal sealed class Publisher
{
	public event Action<string>? Changed;
	public event Func<int, int>? Compute;

	public void Raise(string text) => Changed?.Invoke(text);
	public int Run(int value) => Compute != null ? Compute(value) : -1;
	public int Listeners => Changed != null ? Changed.GetInvocationList().Length : 0;
}

internal sealed class Listener
{
	private readonly string name;
	public Listener(string name) { this.name = name; }
	public void OnChanged(string text) => Console.WriteLine(name + " got " + text);
	public int Triple(int value) => value * 3;
}

internal static unsafe class Program
{
	private static int Add(int a, int b) => a + b;
	private static int Multiply(int a, int b) => a * b;
	private static void Fill(int* values, int count, int value)
	{
		for (int i = 0; i != count; ++i) values[i] = value + i;
	}

	private static int Apply(delegate*<int, int, int> function, int a, int b) => function(a, b);

	private static void FunctionPointers()
	{
		delegate*<int, int, int> add = &Add;
		delegate*<int, int, int> multiply = &Multiply;
		Console.WriteLine(Apply(add, 3, 4));
		Console.WriteLine(Apply(multiply, 3, 4));

		delegate*<int*, int, int, void> fill = &Fill;
		int* values = stackalloc int[4];
		fill(values, 4, 10);
		Console.WriteLine(values[0] + values[3]);

		// function pointers travel as data
		void* raw = add;
		nint number = (nint)multiply;
		Console.WriteLine(((delegate*<int, int, int>)raw)(20, 22));
		Console.WriteLine(((delegate*<int, int, int>)number)(6, 7));

		var table = stackalloc delegate*<int, int, int>[2];
		table[0] = add;
		table[1] = multiply;
		int total = 0;
		for (int i = 0; i != 2; ++i) total += table[i](5, 6);
		Console.WriteLine(total);
	}

	private static int SumOnStack(int count)
	{
		int* values = stackalloc int[count];
		int sum = 0;
		for (int i = 0; i != count; ++i) sum += values[i]; // zeroed
		for (int i = 0; i != count; ++i) values[i] = i;
		for (int i = 0; i != count; ++i) sum += values[i];
		return sum;
	}

	private static void StackMemory()
	{
		// every call gets its own memory, released when it returns
		long total = 0;
		for (int i = 0; i != 20000; ++i) total += SumOnStack(64);
		Console.WriteLine(total);

		Span<byte> bytes = stackalloc byte[16];
		for (int i = 0; i != bytes.Length; ++i) bytes[i] = (byte)(i * 3);
		int sum = 0;
		foreach (byte b in bytes) sum += b;
		Console.WriteLine(sum);

		byte* small = stackalloc byte[3] { 1, 2, 3 };
		Console.WriteLine(small[0] + small[1] + small[2]);

		// constant data the C# compiler keeps in the assembly, in blocks of several sizes
		ReadOnlySpan<byte> three = new byte[] { 1, 2, 3 };
		ReadOnlySpan<byte> four = new byte[] { 1, 2, 3, 4 };
		ReadOnlySpan<byte> five = new byte[] { 1, 2, 3, 4, 5 };
		ReadOnlySpan<byte> eight = new byte[] { 1, 2, 3, 4, 5, 6, 7, 200 };
		Console.WriteLine(three[2] + " " + (four[0] + four[1] + four[2] + four[3]) + " " + five[4] + " " + (eight[0] + eight[7]) + " " + eight.Length);
	}

	private static string Try(Func<string> action)
	{
		try
		{
			return action();
		}
		catch (OverflowException)
		{
			return "overflow";
		}
	}

	private static int maxInt = int.MaxValue;
	private static int minInt = int.MinValue;
	private static uint maxUInt = uint.MaxValue;
	private static long maxLong = long.MaxValue;
	private static long minLong = long.MinValue;
	private static ulong maxULong = ulong.MaxValue;
	private static double big = 1e20;
	private static double small = -3.9;
	private static double notANumber = double.NaN;

	private static void CheckedArithmetic()
	{
		Console.WriteLine(Try(() => checked(maxInt + 1).ToString()));
		Console.WriteLine(Try(() => checked(maxInt - 1).ToString()));
		Console.WriteLine(Try(() => checked(minInt - 1).ToString()));
		Console.WriteLine(Try(() => checked(maxInt * 2).ToString()));
		Console.WriteLine(Try(() => checked(minInt * -1).ToString()));
		Console.WriteLine(Try(() => checked(46341 * (maxInt / 46341)).ToString()));
		Console.WriteLine(Try(() => checked(maxUInt + 1u).ToString()));
		Console.WriteLine(Try(() => checked(maxUInt - maxUInt).ToString()));
		Console.WriteLine(Try(() => checked((maxUInt - maxUInt) - 1u).ToString()));
		Console.WriteLine(Try(() => checked(maxUInt * 2u).ToString()));
		Console.WriteLine(Try(() => checked(maxLong + 1).ToString()));
		Console.WriteLine(Try(() => checked(minLong - 1).ToString()));
		Console.WriteLine(Try(() => checked(maxLong * 2).ToString()));
		Console.WriteLine(Try(() => checked(minLong * -1).ToString()));
		Console.WriteLine(Try(() => checked((maxLong / 3) * 3).ToString()));
		Console.WriteLine(Try(() => checked(maxULong + 1ul).ToString()));
		Console.WriteLine(Try(() => checked(maxULong * 2ul).ToString()));
		Console.WriteLine(Try(() => checked((maxULong / 5ul) * 5ul).ToString()));

		// conversions
		Console.WriteLine(Try(() => checked((byte)maxInt).ToString()));
		Console.WriteLine(Try(() => checked((byte)(maxInt & 0xFF)).ToString()));
		Console.WriteLine(Try(() => checked((sbyte)(maxInt & 0xFF)).ToString()));
		Console.WriteLine(Try(() => checked((short)minInt).ToString()));
		Console.WriteLine(Try(() => checked((ushort)(minInt + maxInt)).ToString()));
		Console.WriteLine(Try(() => checked((uint)minInt).ToString()));
		Console.WriteLine(Try(() => checked((int)maxUInt).ToString()));
		Console.WriteLine(Try(() => checked((int)maxLong).ToString()));
		Console.WriteLine(Try(() => checked((int)(maxLong & 0x7FFFFFFF)).ToString()));
		Console.WriteLine(Try(() => checked((ulong)minLong).ToString()));
		Console.WriteLine(Try(() => checked((long)maxULong).ToString()));
		Console.WriteLine(Try(() => checked((long)(maxULong >> 1)).ToString()));
		Console.WriteLine(Try(() => checked((int)big).ToString()));
		Console.WriteLine(Try(() => checked((long)big).ToString()));
		Console.WriteLine(Try(() => checked((int)small).ToString()));
		Console.WriteLine(Try(() => checked((uint)small).ToString()));
		Console.WriteLine(Try(() => checked((byte)(small + 259.5)).ToString()));
		Console.WriteLine(Try(() => checked((int)notANumber).ToString()));
		Console.WriteLine(Try(() => checked((ulong)(big / 10)).ToString()));
	}

	private static string Describe<T>(T shape) where T : IShape
	{
		return T.Kind + " sides=" + T.Sides() + " dimensions=" + T.Dimensions() + " area=" + shape.Area() + " label=" + shape.Label() + " double=" + shape.Double();
	}

	private static T Sum<T>(T[] values) where T : IAdder<T>
	{
		T total = T.Zero;
		foreach (T value in values) total += value;
		return total;
	}

	private static int CallSides<T>() where T : IShape
	{
		// a static abstract member as a function pointer and as a delegate
		delegate*<int> pointer = &T.Sides;
		Func<int> function = T.Sides;
		return pointer() * 10 + function();
	}

	private static void StaticAbstract()
	{
		Console.WriteLine(Describe(new Square { Size = 3 }));
		Console.WriteLine(Describe(new Segment { Length = 9 }));
		Console.WriteLine(Sum(new[] { new Money(150), new Money(275), new Money(5) }).Cents);
		Console.WriteLine(CallSides<Square>() + CallSides<Segment>());

		IShape[] shapes = { new Square { Size = 5 }, new Segment { Length = 6 } };
		foreach (IShape shape in shapes) Console.WriteLine(shape.Label() + ", " + shape.Double());
	}

	private static void GenericVirtual()
	{
		Node[] nodes = { new IntNode { Value = 7 }, new NamedNode { Value = 8, Name = "eight" } };

		var names = new NameVisitor();
		var counting = new CountingVisitor();
		foreach (Node node in nodes)
		{
			Console.WriteLine(node.Accept(ref names));
			Console.WriteLine(node.Accept(ref counting));
			Console.WriteLine(node.Describe(1.5));
			Console.WriteLine(node.Describe("tag"));
		}
		Console.WriteLine(counting.Count);

		// through the interface, with a class and with a boxed struct behind it
		IVisitor[] visitors = { names, new CountingVisitor { Count = 40 } };
		foreach (IVisitor visitor in visitors)
		{
			Console.WriteLine(visitor.Visit(12));
			Console.WriteLine(visitor.Visit("text"));
			Console.WriteLine(visitor.Visit('c'));
		}
	}

	private static void Layout()
	{
		IntOrFloat bits = default;
		bits.Float = 1.0f;
		Console.WriteLine(bits.Int);
		Console.WriteLine(bits.Byte0 + " " + bits.Byte3);
		bits.Byte3 = 0x40;
		Console.WriteLine(bits.Float);
		Console.WriteLine(sizeof(IntOrFloat));

		Box32 box = default;
		box.First = 1;
		box.Middle = 2;
		box.Last = 3.5;
		Box32 copy = box;
		copy.Middle += 40;
		Console.WriteLine(sizeof(Box32) + " " + box.First + " " + box.Middle + " " + box.Last + " " + copy.Middle);
		Console.WriteLine((int)((byte*)&box.Middle - (byte*)&box) + " " + (int)((byte*)&box.Last - (byte*)&box));

		Padded padded = default;
		padded.A = 5;
		padded.B = 6;
		Console.WriteLine(sizeof(Padded) + " " + (padded.A + padded.B));

		Packed packed;
		packed.Tag = 1;
		packed.Value = 0x01020304;
		packed.Tail = 7;
		Console.WriteLine(sizeof(Packed) + " " + (int)((byte*)&packed.Value - (byte*)&packed) + " " + packed.Value + " " + packed.Tail);

		var buffers = new Buffers[2];
		buffers[1].Padding.A = 11;
		buffers[1].Bits.Int = 0x3FC00000;
		buffers[1].After = 13;
		Console.WriteLine(sizeof(Buffers) + " " + buffers[1].Padding.A + " " + buffers[1].Bits.Float + " " + buffers[1].After + " " + buffers[0].After);

		object boxed = buffers[1];
		Console.WriteLine(((Buffers)boxed).Bits.Float + " " + boxed.Equals(buffers[1]) + " " + boxed.Equals(buffers[0]));
	}

	private static string TypeName<T>() => typeof(T).Name;

	private static string Classify<T>()
	{
		if (typeof(T) == typeof(int)) return "int";
		if (typeof(T) == typeof(string)) return "string";
		return typeof(T).IsValueType ? "other value" : "other reference";
	}

	private static void Types()
	{
		Console.WriteLine(typeof(int).Name + " " + typeof(int).FullName + " " + typeof(int).Namespace);
		Console.WriteLine(typeof(Program).Name + " " + typeof(Node).Name + " " + typeof(IShape).Name);
		Console.WriteLine(TypeName<Square>() + " " + TypeName<string>() + " " + TypeName<int[]>());
		Console.WriteLine(Classify<int>() + ", " + Classify<string>() + ", " + Classify<Square>() + ", " + Classify<Node>());

		object node = new NamedNode();
		Type type = node.GetType();
		Console.WriteLine(type.Name + " " + (type == typeof(NamedNode)) + " " + (type == typeof(IntNode)) + " " + (type != typeof(Node)));
		Console.WriteLine(type.BaseType!.Name + " " + type.BaseType.BaseType!.Name + " " + type.BaseType.BaseType.BaseType!.Name);
		Console.WriteLine(ReferenceEquals(type, new NamedNode().GetType()) + " " + type.Equals(typeof(NamedNode)));
		Console.WriteLine(typeof(Node).IsAssignableFrom(type) + " " + type.IsAssignableFrom(typeof(Node)) + " " + type.IsSubclassOf(typeof(Node)));
		Console.WriteLine(typeof(IVisitor).IsAssignableFrom(typeof(NameVisitor)) + " " + typeof(IVisitor).IsAssignableFrom(typeof(Square)));
		// types nothing is ever created of: interfaces and a class without objects
		Console.WriteLine(typeof(IPart).IsAssignableFrom(typeof(INamedPart)) + " " + typeof(INamedPart).IsAssignableFrom(typeof(IPart)) + " " + typeof(IPart).IsAssignableFrom(typeof(PartBase))
			+ " " + typeof(INamedPart).IsAssignableFrom(typeof(PartBase)) + " " + typeof(System.Collections.ICollection).IsAssignableFrom(typeof(System.Collections.IList))
			+ " " + typeof(System.Collections.IEnumerable).IsAssignableFrom(typeof(System.Collections.Generic.IList<int>)) + " " + typeof(IDisposable).IsAssignableFrom(typeof(INamedPart))
			+ " " + typeof(object).IsAssignableFrom(typeof(IPart)));
		Console.WriteLine(typeof(Node).IsInstanceOfType(node) + " " + typeof(string).IsInstanceOfType(node));
		Console.WriteLine(typeof(Square).IsValueType + " " + type.IsValueType + " " + typeof(Access).IsEnum + " " + typeof(IShape).IsInterface
			+ " " + typeof(Node).IsAbstract + " " + type.IsClass + " " + typeof(int[]).IsArray);
		Console.WriteLine(typeof(int[]).GetElementType()!.Name + " " + new string[1].GetType().Name + " " + 5.GetType().Name + " " + ((object)Access.Read).GetType().Name);

		Type? viaTernary = type.IsValueType ? typeof(int) : typeof(string);
		Console.WriteLine(viaTernary.Name);
	}

	private static void Enums()
	{
		Console.WriteLine(Access.Read.ToString() + " " + Access.All + " " + (Access.Read | Access.Execute) + " " + Access.None + " " + (Access)64 + " " + (Access)65);
		Console.WriteLine(Level.Low + " " + Level.Normal + " " + Level.High + " " + (Level)(-7));
		object boxed = Level.High;
		Console.WriteLine(boxed.ToString() + " " + boxed.Equals(Level.High) + " " + boxed.Equals(Level.Low));
		Console.WriteLine((Access.Read | Access.Write).HasFlag(Access.Write) + " " + Access.Read.HasFlag(Access.Write));
	}

	private static T Create<T>() where T : new() => new T();

	private static void Delegates()
	{
		// a delegate to an instance method of a struct works on its own copy
		var counter = new Counter { Value = 10 };
		Func<int> next = counter.Next;
		Console.WriteLine(next() + " " + next() + " " + counter.Value);
		Func<string> text = counter.ToString;
		Console.WriteLine(text());
		Func<string> number = 42.ToString;
		Console.WriteLine(number());

		Console.WriteLine(Create<Counter>().Value + " " + Create<NameVisitor>().Visit(1) + " " + Create<int>() + " " + Create<IntNode>().Value);
	}

	private static void First(string text) => Console.WriteLine("first " + text);

	private static void Events()
	{
		var publisher = new Publisher();
		var a = new Listener("a");
		var b = new Listener("b");

		publisher.Raise("nothing");
		Console.WriteLine(publisher.Run(1) + " " + publisher.Listeners);

		publisher.Changed += First;
		publisher.Changed += a.OnChanged;
		publisher.Changed += b.OnChanged;
		publisher.Changed += a.OnChanged;
		publisher.Raise("one");
		Console.WriteLine(publisher.Listeners);

		// the last occurrence is removed; removing what is not there changes nothing
		publisher.Changed -= a.OnChanged;
		publisher.Changed -= new Listener("c").OnChanged;
		publisher.Raise("two");
		publisher.Changed -= First;
		publisher.Changed -= b.OnChanged;
		publisher.Raise("three");
		publisher.Changed -= a.OnChanged;
		publisher.Raise("four");
		Console.WriteLine(publisher.Listeners);

		// the result of a combined delegate is that of the last one
		int captured = 100;
		publisher.Compute += a.Triple;
		publisher.Compute += value => value + captured;
		Console.WriteLine(publisher.Run(5));
		publisher.Compute -= a.Triple;
		captured = 200;
		Console.WriteLine(publisher.Run(5));

		Action<string> first = First;
		Action<string> both = first + a.OnChanged;
		Action<string> same = (Action<string>)Delegate.Combine(new Action<string>(First), new Action<string>(a.OnChanged))!;
		Console.WriteLine((both == same) + " " + (both == first) + " " + (both - a.OnChanged == first) + " " + (first - first == null) + " " + both.Equals(same));
		Console.WriteLine(ReferenceEquals(both.Target, a) + " " + (first.Target == null) + " " + both.GetInvocationList().Length);
	}

	private static int Total(IEnumerable<int> values)
	{
		int total = 0;
		foreach (int value in values) total += value;
		return total;
	}

	private static string Join<T>(IReadOnlyList<T> values)
	{
		string text = "";
		for (int i = 0; i != values.Count; ++i) text += (i == 0 ? "" : ",") + values[i];
		return text;
	}

	private static void ArrayInterfaces()
	{
		// arrays are lists of their element type
		int[] numbers = { 3, 1, 4, 1, 5 };
		string[] words = { "b", "a", "c" };
		Console.WriteLine(Total(numbers) + " " + Join(numbers) + " " + Join(words));

		IList<int> list = numbers;
		list[1] = 9;
		Console.WriteLine(list.Count + " " + list[1] + " " + numbers[1] + " " + list.IndexOf(4) + " " + list.Contains(7) + " " + list.IsReadOnly);
		try
		{
			list.Add(1);
		}
		catch (NotSupportedException)
		{
			Console.WriteLine("fixed size");
		}

		var copy = new List<int>(numbers);
		copy.AddRange(new[] { 10, 20 });
		Console.WriteLine(copy.Count + " " + numbers.Where(value => value > 3).Sum() + " " + words.OrderBy(word => word).First() + " " + words.Select(word => word + word).Last());

		object boxed = words;
		Console.WriteLine((boxed is IEnumerable<string>) + " " + (boxed is IList<string>) + " " + (boxed is IEnumerable<int>) + " " + (boxed is IEnumerable) + " " + (boxed is ICollection<string>));
		int count = 0;
		foreach (object? item in (IEnumerable)boxed) ++count;
		var untyped = (IList)boxed;
		Console.WriteLine(count + " " + untyped[2] + " " + untyped.IndexOf("a") + " " + untyped.Contains(3) + " " + ((ICollection)boxed).Count);

		ICollection<string> collection = words;
		var target = new string[4];
		collection.CopyTo(target, 1);
		Console.WriteLine(target[1] + target[2] + target[3] + " " + (target[0] == null));
	}

	private static int Main()
	{
		FunctionPointers();
		StackMemory();
		CheckedArithmetic();
		StaticAbstract();
		GenericVirtual();
		Layout();
		Types();
		Enums();
		Delegates();
		Events();
		ArrayInterfaces();
		return 13;
	}
}
