using System;
using System.Buffers;
using System.Runtime.CompilerServices;

// Span, ReadOnlySpan, Unsafe and the array members that go with them (Empty, Clone).
internal static unsafe class Program
{
	private struct Pair
	{
		public int A;
		public long B;
	}

	private static void Print(string label, bool value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, long value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, ReadOnlySpan<int> values)
	{
		Console.Write(label);
		Console.Write(" =");
		for (int i = 0; i < values.Length; i++)
		{
			Console.Write(" ");
			Console.Write(values[i]);
		}
		Console.WriteLine();
	}

	private static void Print(string label, ReadOnlySpan<char> text)
	{
		Console.Write(label);
		Console.Write(" = '");
		foreach (char c in text) Console.Write(c);
		Console.WriteLine("'");
	}

	private static int Sum(ReadOnlySpan<int> values)
	{
		int sum = 0;
		foreach (int value in values) sum += value;
		return sum;
	}

	private static void Double(Span<int> values)
	{
		foreach (ref int value in values) value *= 2;
	}

	private static void Arrays()
	{
		int[] array = { 1, 2, 3, 4, 5, 6 };
		Span<int> all = array;
		Span<int> middle = array.AsSpan(1, 4);
		Print("all", all);
		Print("middle", middle);
		Print("lengths", all.Length * 10 + middle.Length);

		middle[0] = 20;
		middle[3] = 50;
		Print("written through", array);

		ref int first = ref all[0];
		first = 10;
		Print("by reference", array[0]);

		Double(all.Slice(4));
		Print("doubled tail", array);
		Print("sum", Sum(array));
		Print("sum of a slice", Sum(all.Slice(1, 2)));

		all.Slice(2, 2).Clear();
		Print("cleared", array);
		array.AsSpan(4).Fill(9);
		Print("filled", array);

		var copy = new int[8];
		all.CopyTo(copy);
		Print("copied", copy);
		Print("too short", all.TryCopyTo(new int[5]));
		Print("long enough", all.TryCopyTo(copy.AsSpan(2)));
		Print("copied again", copy);

		// source and destination may overlap
		Span<int> overlapping = copy;
		overlapping.Slice(0, 6).CopyTo(overlapping.Slice(2));
		Print("moved up", copy);
		overlapping.Slice(2).CopyTo(overlapping);
		Print("moved down", copy);

		int[] made = all.Slice(1, 3).ToArray();
		made[0] = -1;
		Print("ToArray", made);
		Print("the span stays", array);

		Print("same", all.Slice(1, 2) == array.AsSpan(1, 2));
		Print("other length", all.Slice(1, 2) == array.AsSpan(1, 3));
		Print("other start", all.Slice(1, 2) != array.AsSpan(2, 2));

		Print("empty", Span<int>.Empty.Length);
		Print("default", default(Span<int>).IsEmpty);
		Print("no array", ((int[]?)null).AsSpan().IsEmpty);
		Print("end of the array", array.AsSpan(6).Length);
		Print("no elements", Sum(ReadOnlySpan<int>.Empty));
	}

	private static void Limits()
	{
		int[] array = { 1, 2, 3 };
		Span<int> span = array;

		try
		{
			span[3] = 1;
			Console.WriteLine("unreachable");
		}
		catch (IndexOutOfRangeException)
		{
			Console.WriteLine("index after the end");
		}

		try
		{
			int index = -1;
			Console.WriteLine(span[index]);
		}
		catch (IndexOutOfRangeException)
		{
			Console.WriteLine("index before the start");
		}

		try
		{
			span.Slice(2, 2);
			Console.WriteLine("unreachable");
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("slice after the end");
		}

		try
		{
			array.AsSpan(4);
			Console.WriteLine("unreachable");
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("span after the end");
		}

		try
		{
			span.CopyTo(new int[2]);
			Console.WriteLine("unreachable");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("destination too short");
		}
	}

	private static void Memory()
	{
		int local = 5;
		var one = new Span<int>(ref local);
		one[0]++;
		Print("a local", local * 10 + one.Length);

		int[] array = { 1, 2, 3, 4 };
		fixed (int* pointer = array)
		{
			var span = new Span<int>(pointer + 1, 2);
			span[1] = 30;
			Print("from a pointer", span);
		}
		Print("the array behind it", array);

		Span<Pair> pairs = new Pair[3];
		pairs[1].A = 4;
		pairs[1].B = 5;
		pairs[2] = pairs[1];
		pairs[2].B++;
		Print("structs", pairs[0].A + pairs[1].A * 10 + pairs[1].B * 100 + pairs[2].A * 1000 + pairs[2].B * 10000);

		Span<string?> names = new string?[2];
		names[1] = "second";
		names.Fill("all");
		Console.WriteLine("references: " + names[0] + " " + names[1]);
		names.Clear();
		Print("cleared references", names[0] == null && names[1] == null);
	}

	private static void Text()
	{
		ReadOnlySpan<char> text = "hello world".AsSpan();
		Print("text", text);
		Print("length", text.Length);
		Print("word", text.Slice(6));
		Print("part", "hello world".AsSpan(3, 5));
		Print("rest", "hello world".AsSpan(9));
		Print("no text", ((string?)null).AsSpan().Length);
		Print("equal", text.Slice(0, 5).SequenceEqual("hello".AsSpan()));
		Print("different", text.Slice(0, 5).SequenceEqual("help!".AsSpan()));
		Print("shorter", text.SequenceEqual("hello".AsSpan()));

		char[] letters = text.Slice(0, 5).ToArray();
		Span<char> writable = letters;
		writable[0] = 'j';
		Print("changed copy", writable);
		Print("unchanged text", text.Slice(0, 5));
	}

	private static void UnsafeOperations()
	{
		Print("SizeOf<byte>", Unsafe.SizeOf<byte>());
		Print("SizeOf<int>", Unsafe.SizeOf<int>());
		Print("SizeOf<double>", Unsafe.SizeOf<double>());
		Print("SizeOf<Pair>", Unsafe.SizeOf<Pair>() >= sizeof(int) + sizeof(long));

		int[] array = { 1, 2, 3, 4 };
		ref int third = ref Unsafe.Add(ref array[0], 2);
		third = 30;
		Print("Add", array);
		Print("Subtract", Unsafe.Subtract(ref third, 1));
		Print("AreSame", Unsafe.AreSame(ref third, ref array[2]));
		Print("AreSame (other)", Unsafe.AreSame(ref third, ref array[1]));

		int negative = -1;
		Print("As", Unsafe.As<int, uint>(ref negative));
		Unsafe.As<int, uint>(ref negative) = 3000000000;
		Print("As (written)", negative);

		Print("NullRef", Unsafe.IsNullRef(ref Unsafe.NullRef<int>()));
		Print("no NullRef", Unsafe.IsNullRef(ref negative));

		long value = 0x0102030405060708;
		void* pointer = Unsafe.AsPointer(ref value);
		Print("Read", Unsafe.Read<long>(pointer) == value);
		Unsafe.Write(pointer, 77L);
		Print("Write", value);
		Unsafe.AsRef<long>(pointer) += 1;
		Print("AsRef", value);
	}

	private static void ArrayMembers()
	{
		Print("Empty", Array.Empty<int>().Length);
		Print("Empty: one instance", ReferenceEquals(Array.Empty<string>(), Array.Empty<string>()));

		int[] numbers = { 1, 2, 3 };
		var clone = (int[])numbers.Clone();
		clone[0] = 100;
		Print("clone", clone);
		Print("original", numbers);

		string[] names = { "a", "b" };
		var sameNames = (string[])names.Clone();
		Print("clone: other array", !ReferenceEquals(names, sameNames));
		Print("clone: same elements", ReferenceEquals(names[1], sameNames[1]) && sameNames.Length == 2);

		var pairs = new Pair[2];
		pairs[1].B = 8;
		var samePairs = (Pair[])pairs.Clone();
		pairs[1].B = 9;
		Print("clone: structs", samePairs[1].B);
		Print("clone: nothing", ((int[])new int[0].Clone()).Length);
	}

	private static void Segments()
	{
		int[] array = { 1, 2, 3, 4, 5, 6 };
		var segment = new ArraySegment<int>(array, 2, 3);
		Span<int> span = segment;
		ReadOnlySpan<int> readOnly = segment;
		Print("segment", span);
		span[0] = 30;
		Print("read-only segment", readOnly);
		Print("written through the segment", array);
		Print("segment of all", ((Span<int>)new ArraySegment<int>(array)).Length);
		Print("no segment", ((ReadOnlySpan<int>)default(ArraySegment<int>)).IsEmpty);
	}

	private static void TextComparisons()
	{
		ReadOnlySpan<char> text = "Hello World".AsSpan();
		Print("starts ordinal", text.StartsWith("hello".AsSpan(), StringComparison.Ordinal));
		Print("starts ignoring case", text.StartsWith("hello".AsSpan(), StringComparison.OrdinalIgnoreCase));
		Print("starts longer", text.StartsWith("Hello World!".AsSpan(), StringComparison.Ordinal));
		Print("starts empty", text.StartsWith(default, StringComparison.Ordinal));
		Print("ends ordinal", text.EndsWith("World".AsSpan(), StringComparison.Ordinal));
		Print("ends ignoring case", text.EndsWith("WORLD".AsSpan(), StringComparison.OrdinalIgnoreCase));
		Print("ends other", text.EndsWith("word".AsSpan(), StringComparison.OrdinalIgnoreCase));
		Print("equals", text.Equals("hello world".AsSpan(), StringComparison.Ordinal));
		Print("equals ignoring case", text.Equals("hello world".AsSpan(), StringComparison.OrdinalIgnoreCase));
		Print("contains", text.Contains("lo W".AsSpan(), StringComparison.Ordinal));
		Print("contains ignoring case", text.Contains("O WOR".AsSpan(), StringComparison.OrdinalIgnoreCase));
		Print("index", text.IndexOf("o".AsSpan(), StringComparison.Ordinal));
		Print("index ignoring case", text.IndexOf("WORLD".AsSpan(), StringComparison.OrdinalIgnoreCase));
		Print("index missing", text.IndexOf("x".AsSpan(), StringComparison.OrdinalIgnoreCase));
		Print("last index", text.LastIndexOf("O".AsSpan(), StringComparison.OrdinalIgnoreCase));
		Print("compare", Math.Sign(text.CompareTo("hello world".AsSpan(), StringComparison.Ordinal)));
		Print("compare ignoring case", text.CompareTo("hello world".AsSpan(), StringComparison.OrdinalIgnoreCase));
		Print("compare shorter", Math.Sign(text.CompareTo("Hello".AsSpan(), StringComparison.Ordinal)));

		// elements compared by a comparer
		ReadOnlySpan<string> words = new[] { "one", "Two", "three" };
		Print("contains by comparer", words.Contains("two", StringComparer.OrdinalIgnoreCase));
		Print("contains by default", words.Contains("two", null));
		Print("index by comparer", words.IndexOf("THREE", StringComparer.OrdinalIgnoreCase));
		Print("last index by comparer", words.LastIndexOf("ONE", StringComparer.OrdinalIgnoreCase));
		Print("equal by comparer", words.SequenceEqual(new[] { "ONE", "TWO", "THREE" }, StringComparer.OrdinalIgnoreCase));
		Print("equal by default", words.SequenceEqual(new[] { "ONE", "TWO", "THREE" }, null));
	}

	private static void Pools()
	{
		MemoryPool<byte> pool = MemoryPool<byte>.Shared;
		Print("same pool", ReferenceEquals(pool, MemoryPool<byte>.Shared));
		Print("largest block", pool.MaxBufferSize);

		using (IMemoryOwner<byte> owner = pool.Rent(100))
		{
			Memory<byte> memory = owner.Memory;
			Print("at least what was asked for", memory.Length >= 100);
			Span<byte> bytes = memory.Span.Slice(0, 5);
			for (int i = 0; i < bytes.Length; ++i) bytes[i] = (byte)(i * 3);
			Print("written through the block", owner.Memory.Span[1] + owner.Memory.Span[4]);
		}

		IMemoryOwner<long> longs = MemoryPool<long>.Shared.Rent();
		Print("default size", longs.Memory.Length >= 512);
		longs.Dispose();
		longs.Dispose();
		try
		{
			Print("after dispose", longs.Memory.Length);
		}
		catch (ObjectDisposedException)
		{
			Print("after dispose", "ObjectDisposedException");
		}

		try
		{
			pool.Rent(-2);
		}
		catch (ArgumentOutOfRangeException e)
		{
			Print("negative size", e.ParamName);
		}
		Print("nothing asked for", MemoryPool<char>.Shared.Rent(0).Memory.Length >= 0);
	}

	private static int Main()
	{
		Arrays();
		Limits();
		Memory();
		Text();
		TextComparisons();
		UnsafeOperations();
		ArrayMembers();
		Segments();
		Pools();
		return 0;
	}
}
