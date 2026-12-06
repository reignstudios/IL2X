using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// Multi-dimensional arrays (T[,], T[,,]): creation, element access by value, by reference and through pointers,
// initializers, the members of System.Array, generics, type checks and the exceptions of invalid accesses.
// The expected output is what the same program prints on .NET.

internal struct Handle
{
	public int Value;
	public Handle(int value) { Value = value; }
}

internal struct Particle
{
	public int Id;
	public double Mass;
	public byte Kind;
	public long Stamp;
	public float Charge;

	public Particle(int id, double mass, byte kind, long stamp, float charge)
	{
		Id = id;
		Mass = mass;
		Kind = kind;
		Stamp = stamp;
		Charge = charge;
	}

	public void Grow()
	{
		++Id;
		Mass *= 2;
	}

	public readonly int Weight() => Id * 10 + Kind;
	public override string ToString() => Id + ":" + Mass + ":" + Kind + ":" + Stamp + ":" + Charge;
}

internal struct Tagged
{
	public string? Name;
	public int Value;
	public object? Extra;

	public override string ToString() => (Name ?? "null") + "=" + Value;
}

internal enum Color : byte
{
	Red,
	Green,
	Blue
}

internal sealed class Board
{
	public static int[,]? Shared;
	public readonly int[,] Cells = new int[3, 3];
	public string[,]? Labels;

	public int Trace()
	{
		int trace = 0;
		for (int i = 0; i != Cells.GetLength(0); ++i) trace += Cells[i, i];
		return trace;
	}
}

internal struct Holder
{
	public double[,,] Data;
	public int Tag;
}

internal sealed class Grid<T>
{
	private readonly T[,] cells;

	public Grid(int rows, int columns)
	{
		cells = new T[rows, columns];
	}

	public int Rows => cells.GetLength(0);
	public int Columns => cells.GetLength(1);
	public T[,] Cells => cells;

	public T this[int row, int column]
	{
		get => cells[row, column];
		set => cells[row, column] = value;
	}

	public ref T At(int row, int column) => ref cells[row, column];

	public void Fill(T value)
	{
		for (int row = 0; row != Rows; ++row)
		{
			for (int column = 0; column != Columns; ++column) cells[row, column] = value;
		}
	}

	public string Describe()
	{
		string text = typeof(T).Name + " " + Rows + "x" + Columns + ":";
		foreach (T cell in cells) text += " " + cell;
		return text;
	}
}

internal static unsafe class Program
{
	private static readonly int[,] Identity = { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };
	private static readonly string[,] Words = { { "north", "east" }, { "south", "west" } };
	private static double[,,]? cube;
	private static int calls;

	// ---- helpers ----

	private static string Text<T>(T[,] array)
	{
		string text = "[";
		for (int i = 0; i != array.GetLength(0); ++i)
		{
			if (i != 0) text += " |";
			for (int j = 0; j != array.GetLength(1); ++j) text += " " + array[i, j];
		}
		return text + " ]";
	}

	private static string Text<T>(T[,,] array)
	{
		string text = "[";
		for (int i = 0; i != array.GetLength(0); ++i)
		{
			if (i != 0) text += " #";
			for (int j = 0; j != array.GetLength(1); ++j)
			{
				if (j != 0) text += " |";
				for (int k = 0; k != array.GetLength(2); ++k) text += " " + array[i, j, k];
			}
		}
		return text + " ]";
	}

	private static string Shape(Array array)
	{
		string text = array.Rank + ":";
		for (int dimension = 0; dimension != array.Rank; ++dimension)
		{
			text += (dimension == 0 ? "" : "x") + array.GetLength(dimension);
		}
		return text + "=" + array.Length;
	}

	private static int Next()
	{
		return ++calls;
	}

	// ---- int and double ----

	private static void Basics()
	{
		var grid = new int[3, 4];
		Console.WriteLine(grid.Length + " " + grid.Rank + " " + grid.GetLength(0) + " " + grid.GetLength(1) + " " + grid.GetLowerBound(0) + " " + grid.GetLowerBound(1)
			+ " " + grid.GetUpperBound(0) + " " + grid.GetUpperBound(1) + " " + grid.LongLength + " " + grid.GetLongLength(1));
		Console.WriteLine(Text(grid));

		for (int i = 0; i != 3; ++i)
		{
			for (int j = 0; j != 4; ++j) grid[i, j] = i * 10 + j;
		}
		Console.WriteLine(Text(grid));

		grid[1, 2] += 100;
		grid[2, 3]++;
		--grid[0, 0];
		grid[2, 0] *= 7;
		grid[0, 3] <<= 4;
		grid[1, 1] = grid[1, 0] + grid[0, 1];
		grid[2, 1] = -grid[2, 1];
		int old = grid[2, 2]++;
		Console.WriteLine(Text(grid) + " " + old);

		int sum = 0;
		string order = "";
		foreach (int value in grid)
		{
			sum += value;
			order += value + ",";
		}
		Console.WriteLine(sum + " " + order);

		var block = new int[2, 3, 4];
		for (int i = 0; i != 2; ++i)
		{
			for (int j = 0; j != 3; ++j)
			{
				for (int k = 0; k != 4; ++k) block[i, j, k] = i * 100 + j * 10 + k;
			}
		}
		Console.WriteLine(block.Length + " " + block.Rank + " " + block.GetLength(0) + " " + block.GetLength(1) + " " + block.GetLength(2) + " " + block.GetUpperBound(2)
			+ " " + block[1, 2, 3] + " " + block[0, 2, 1] + " " + block[1, 0, 0]);

		// the last index varies fastest
		int previous = -1;
		bool rowMajor = true;
		int count = 0;
		foreach (int value in block)
		{
			if (value <= previous) rowMajor = false;
			previous = value;
			++count;
		}
		Console.WriteLine(count + " " + rowMajor);

		block[1, 1, 1] -= 1000;
		block[0, 0, 3] ^= 0xFF;
		Console.WriteLine(Text(block));

		var doubles = new double[2, 2];
		doubles[0, 1] = 1.5;
		doubles[1, 0] = doubles[0, 1] * 3;
		doubles[1, 1] -= 0.25;
		doubles[0, 0] = doubles[1, 0] / 2 + doubles[1, 1];
		doubles[0, 1] += 100;
		Console.WriteLine(Text(doubles));

		var volume = new double[2, 2, 3];
		volume[1, 1, 2] = 0.125;
		volume[0, 1, 0] = -2.5;
		volume[1, 0, 1] = volume[1, 1, 2] + volume[0, 1, 0];
		double total = 0;
		foreach (double value in volume) total += value;
		Console.WriteLine(Text(volume) + " " + total);

		// the members of System.Array work on both kinds of arrays
		Array any = grid;
		int[] vector = new int[5];
		Array flat = vector;
		Console.WriteLine(any.Length + " " + any.Rank + " " + any.GetLength(1) + " " + Shape(any) + " " + Shape(block) + " " + Shape(volume));
		Console.WriteLine(flat.Length + " " + flat.Rank + " " + flat.GetLength(0) + " " + flat.GetLowerBound(0) + " " + flat.GetUpperBound(0) + " " + Shape(flat) + " " + Shape(new string[0]));

		// the order of evaluation: indices from left to right, then the value
		calls = 0;
		var steps = new int[4, 4];
		steps[Next(), Next()] = Next();
		steps[Next() - 4, Next() - 4] += Next();
		Console.WriteLine(steps[1, 2] + " " + steps[0, 1] + " " + calls);
	}

	// ---- structs ----

	private static int Total(in Particle particle) => particle.Id + particle.Kind;

	private static void Reset(out Particle particle)
	{
		particle = new Particle(-1, -1, 1, -1, -1);
	}

	private static void Swap<T>(ref T left, ref T right)
	{
		T temp = left;
		left = right;
		right = temp;
	}

	private static Handle[,] MakeHandles(int height, int width)
	{
		var handles = new Handle[height, width];
		for (int row = 0; row != height; ++row)
		{
			for (int column = 0; column != width; ++column) handles[row, column] = new Handle(row * width + column);
		}
		return handles;
	}

	private static void Structs()
	{
		var particles = new Particle[2, 3];
		Console.WriteLine(particles[1, 1].ToString() + " " + particles.Length);

		particles[0, 1] = new Particle(1, 0.5, 2, 3000000000L, 1.5f);
		particles[1, 2].Id = 7;
		particles[1, 2].Mass = 2.25;
		particles[1, 2].Stamp = -1;
		particles[1, 2].Id += 5;
		particles[1, 2].Charge -= 0.5f;
		particles[0, 1].Grow();

		ref Particle element = ref particles[1, 0];
		element.Id = 42;
		element.Kind = 9;
		element.Mass += 1.5;
		Console.WriteLine(particles[0, 1].ToString() + " " + particles[1, 2] + " " + particles[1, 0] + " " + particles[0, 0]);
		Console.WriteLine(particles[0, 1].Weight() + " " + Total(in particles[1, 2]) + " " + Total(particles[1, 0]));

		Reset(out particles[0, 0]);
		Swap(ref particles[0, 0], ref particles[1, 2]);
		Particle copy = particles[1, 0];
		copy.Id = -100;
		Console.WriteLine(Text(particles));

		int ids = 0;
		double mass = 0;
		foreach (Particle particle in particles)
		{
			ids += particle.Id;
			mass += particle.Mass;
		}
		Console.WriteLine(ids + " " + mass);

		var cloud = new Particle[2, 2, 2];
		cloud[1, 0, 1] = particles[0, 1];
		cloud[1, 0, 1].Grow();
		cloud[0, 1, 1].Stamp = long.MinValue;
		ref Particle far = ref cloud[1, 1, 1];
		far = cloud[1, 0, 1];
		far.Kind = 200;
		Console.WriteLine(cloud[1, 0, 1].ToString() + " " + cloud[1, 1, 1] + " " + cloud[0, 1, 1] + " " + cloud[0, 0, 0].Weight() + " " + cloud[1, 1, 1].Weight());

		// what a physics demo does with its body handles
		var handles = new Handle[3, 2, 4];
		for (int x = 0; x != handles.GetLength(0); ++x)
		{
			for (int y = 0; y != handles.GetLength(1); ++y)
			{
				for (int z = 0; z != handles.GetLength(2); ++z) handles[x, y, z] = new Handle(x * 100 + y * 10 + z);
			}
		}
		int links = 0;
		for (int x = 0; x != handles.GetLength(0) - 1; ++x)
		{
			for (int y = 0; y != handles.GetLength(1); ++y)
			{
				for (int z = 0; z != handles.GetLength(2); ++z) links += handles[x + 1, y, z].Value - handles[x, y, z].Value + handles[x, y, z].Value % 10;
			}
		}
		Console.WriteLine(links + " " + handles[2, 1, 3].Value + " " + handles.Length);

		Handle[,] plane = MakeHandles(3, 5);
		int diagonal = 0;
		for (int i = 0; i != plane.GetLength(0); ++i) diagonal += plane[i, i].Value;
		plane[2, 4].Value *= 2;
		Console.WriteLine(Shape(plane) + " " + diagonal + " " + plane[2, 4].Value + " " + plane[1, 0].Value);
	}

	// ---- references ----

	private static void References()
	{
		var names = new string[2, 3];
		Console.WriteLine((names[1, 2] == null) + " " + names.Length);
		names[0, 0] = "a";
		names[1, 2] = "z";
		names[0, 1] = names[0, 0] + names[1, 2];
		names[1, 2] += "!";
		names[1, 0] = 5.ToString();
		string joined = "";
		foreach (string? name in names) joined += (name ?? "-") + ";";
		Console.WriteLine(joined + " " + names[0, 1].Length);

		ref string slot = ref names[0, 2];
		slot = "slot";
		Swap(ref names[0, 0], ref names[1, 2]);
		Console.WriteLine(Text(names));

		var deep = new string[2, 2, 2];
		deep[1, 0, 1] = "deep";
		deep[0, 1, 0] = deep[1, 0, 1] + "er";
		Console.WriteLine(Text(deep) + " " + (deep[1, 1, 1] == null));

		var objects = new object[2, 2];
		objects[0, 0] = 5;
		objects[0, 1] = "five";
		objects[1, 0] = new int[,] { { 1 } };
		objects[1, 1] = objects;
		Console.WriteLine(objects[0, 0] + " " + objects[0, 1] + " " + (objects[1, 0] is int[,]) + " " + ReferenceEquals(objects[1, 1], objects) + " " + ((int[,])objects[1, 0])[0, 0]);

		var tagged = new Tagged[2, 2];
		tagged[0, 1].Name = "first";
		tagged[0, 1].Value = 1;
		tagged[1, 0] = new Tagged { Name = "second", Value = 2, Extra = names };
		ref Tagged last = ref tagged[1, 1];
		last.Name = tagged[0, 1].Name + "+" + tagged[1, 0].Name;
		last.Value = tagged[0, 1].Value + tagged[1, 0].Value;
		last.Extra = last.Value;
		Console.WriteLine(Text(tagged) + " " + ReferenceEquals(tagged[1, 0].Extra, names) + " " + tagged[1, 1].Extra + " " + (tagged[0, 0].Extra == null));

		var layers = new Tagged[2, 1, 2];
		layers[1, 0, 1] = tagged[1, 1];
		layers[0, 0, 1].Name = "layer";
		Console.WriteLine(Text(layers));
	}

	// ---- pointers and references to the elements ----

	private static void Pointers()
	{
		var grid = new int[3, 4];
		for (int i = 0; i != 3; ++i)
		{
			for (int j = 0; j != 4; ++j) grid[i, j] = i * 4 + j;
		}

		fixed (int* pointer = grid)
		{
			bool inOrder = true;
			for (int n = 0; n != grid.Length; ++n)
			{
				if (pointer[n] != n) inOrder = false;
			}
			pointer[5] = 500;
			Console.WriteLine(inOrder + " " + grid[1, 1] + " " + (pointer == null));
		}

		fixed (int* pointer = &grid[1, 0])
		{
			pointer[4] += 1;
			Console.WriteLine(pointer[0] + " " + pointer[-1] + " " + pointer[4] + " " + grid[2, 0]);
		}

		var empty = new int[0, 3];
		fixed (int* pointer = empty)
		{
			Console.WriteLine(pointer == null);
		}

		var particles = new Particle[2, 2];
		particles[1, 0].Id = 10;
		fixed (Particle* pointer = particles)
		{
			pointer[3].Id = pointer[2].Id + 1;
			pointer[1].Mass = 0.75;
		}
		Console.WriteLine(particles[1, 1].Id + " " + particles[0, 1].Mass);

		var bytes = new byte[2, 2, 2];
		fixed (byte* pointer = bytes)
		{
			for (int n = 0; n != 8; ++n) pointer[n] = (byte)(n * 3);
		}
		Console.WriteLine(Text(bytes));

		Span<int> span = MemoryMarshal.CreateSpan(ref grid[0, 0], grid.Length);
		span[7] = 77;
		ref int first = ref grid[0, 0];
		Unsafe.Add(ref first, 11) = 1100;
		ref byte data = ref MemoryMarshal.GetArrayDataReference((Array)grid);
		Console.WriteLine(span.Length + " " + grid[1, 3] + " " + grid[2, 3] + " " + Unsafe.AreSame(ref Unsafe.As<byte, int>(ref data), ref grid[0, 0])
			+ " " + Unsafe.AreSame(ref Unsafe.Add(ref first, 6), ref grid[1, 2]));
	}

	// ---- initializers ----

	private static void Initializers()
	{
		int[,] ints = new int[,] { { 1, 2, 3 }, { 4, 5, 6 } };
		double[,] doubles = { { 1.5, 2.5 }, { 3.5, 4.5 }, { -5.5, 6.25 } };
		byte[,,] bytes = { { { 1, 2 }, { 3, 4 }, { 5, 6 } }, { { 7, 8 }, { 9, 10 }, { 11, 255 } } };
		long[,] longs = { { 1L, -2L, 3000000000L }, { long.MinValue, 5L, long.MaxValue } };
		char[,] chars = { { 'a', 'b', 'c' }, { 'x', 'y', 'z' } };
		short[,] shorts = { { 1, -2 }, { 300, -400 }, { 32767, -32768 } };
		float[,] floats = { { 0.5f, 1.5f, -2.5f }, { 1024f, 0.25f, 3f } };
		bool[,] flags = { { true, false, true }, { false, false, true } };
		Color[,] colors = { { Color.Red, Color.Green, Color.Blue }, { Color.Blue, Color.Green, Color.Red } };
		string[,] words = { { "a", "b" }, { "c", "d" } };
		uint[,,] cubes = new uint[2, 2, 2] { { { 1, 2 }, { 3, 4 } }, { { 5, 6 }, { 7, 4000000000 } } };

		Console.WriteLine(Text(ints) + " " + Shape(ints));
		Console.WriteLine(Text(doubles) + " " + Shape(doubles));
		Console.WriteLine(Text(bytes) + " " + Shape(bytes));
		Console.WriteLine(Text(longs));
		Console.WriteLine(Text(chars) + " " + Text(shorts));
		Console.WriteLine(Text(floats) + " " + Text(flags));
		Console.WriteLine(Text(colors) + " " + Text(words) + " " + Text(cubes));
		Console.WriteLine(Text(Identity) + " " + Text(Words) + " " + Identity[2, 2] + Words[1, 0]);

		int seed = 3;
		int[,] computed = { { seed, seed * 2 }, { seed * seed, Next() - Next() } };
		Console.WriteLine(Text(computed));
	}

	// ---- parameters, results, fields ----

	private static double[,] Multiply(double[,] left, double[,] right)
	{
		int rows = left.GetLength(0);
		int columns = right.GetLength(1);
		int inner = left.GetLength(1);
		var result = new double[rows, columns];
		for (int i = 0; i != rows; ++i)
		{
			for (int j = 0; j != columns; ++j)
			{
				double sum = 0;
				for (int k = 0; k != inner; ++k) sum += left[i, k] * right[k, j];
				result[i, j] = sum;
			}
		}
		return result;
	}

	private static int[,] Transpose(int[,] source)
	{
		var result = new int[source.GetLength(1), source.GetLength(0)];
		for (int i = 0; i <= source.GetUpperBound(0); ++i)
		{
			for (int j = 0; j <= source.GetUpperBound(1); ++j) result[j, i] = source[i, j];
		}
		return result;
	}

	private static void Negate(int[,] array)
	{
		for (int i = 0; i != array.GetLength(0); ++i)
		{
			for (int j = 0; j != array.GetLength(1); ++j) array[i, j] = -array[i, j];
		}
	}

	private static void Replace(ref int[,] array, out string[,,] labels)
	{
		array = new int[1, 2] { { array[0, 0], array.Length } };
		labels = new string[1, 1, 2];
		labels[0, 0, 1] = "label";
	}

	private static void Members()
	{
		double[,] product = Multiply(new double[,] { { 1, 2 }, { 3, 4 }, { 5, 6 } }, new double[,] { { 0.5, 1, 0 }, { 2, 0, -1 } });
		Console.WriteLine(Text(product) + " " + Shape(product));

		int[,] source = { { 1, 2, 3 }, { 4, 5, 6 } };
		int[,] transposed = Transpose(source);
		Negate(transposed);
		Console.WriteLine(Text(transposed) + " " + Text(Transpose(Transpose(source))));

		Replace(ref source, out string[,,] labels);
		Console.WriteLine(Text(source) + " " + Text(labels));

		var board = new Board();
		board.Cells[0, 0] = 3;
		board.Cells[1, 1] = 4;
		board.Cells[2, 2] = 5;
		board.Cells[0, 2] = 100;
		board.Labels = new string[1, 2];
		board.Labels[0, 1] = "label";
		Board.Shared = board.Cells;
		Board.Shared[1, 1] *= 10;
		Console.WriteLine(board.Trace() + " " + Text(board.Cells) + " " + Text(board.Labels) + " " + ReferenceEquals(Board.Shared, board.Cells));

		Holder holder;
		holder.Tag = 1;
		holder.Data = new double[1, 2, 2];
		holder.Data[0, 1, 1] = 9.5;
		Holder second = holder;
		second.Data[0, 0, 0] = 0.5;
		cube = holder.Data;
		cube[0, 1, 0] += cube[0, 1, 1] + cube[0, 0, 0];
		Console.WriteLine(Text(holder.Data) + " " + ReferenceEquals(cube, second.Data));

		// arrays of arrays
		int[][,] list = new int[2][,];
		list[0] = new int[1, 2];
		list[1] = new int[,] { { 1, 2 }, { 3, 4 } };
		list[0][0, 1] = list[1][1, 0] + list[1][0, 1];
		int[,][] jagged = new int[2, 2][];
		jagged[1, 0] = new[] { 7, 8, 9 };
		jagged[0, 1] = new int[1];
		jagged[1, 0][2] += jagged[0, 1].Length;
		Console.WriteLine(Text(list[0]) + " " + Text(list[1]) + " " + jagged[1, 0][2] + " " + (jagged[0, 0] == null) + " " + jagged[1, 0].Length);

		// captured by a lambda
		var grid = new int[2, 2];
		Func<int, int, int> read = (i, j) => grid[i, j];
		Action<int, int, int> write = (i, j, value) => grid[i, j] = value;
		write(1, 0, 6);
		write(0, 1, read(1, 0) * 7);
		Console.WriteLine(read(0, 1) + " " + Text(grid));
	}

	// ---- generics ----

	private static T[,] Filled<T>(int rows, int columns, T value)
	{
		var result = new T[rows, columns];
		for (int i = 0; i != rows; ++i)
		{
			for (int j = 0; j != columns; ++j) result[i, j] = value;
		}
		return result;
	}

	private static T[,,] Created<T>(int a, int b, int c, Func<int, int, int, T> create)
	{
		var result = new T[a, b, c];
		for (int i = 0; i != a; ++i)
		{
			for (int j = 0; j != b; ++j)
			{
				for (int k = 0; k != c; ++k) result[i, j, k] = create(i, j, k);
			}
		}
		return result;
	}

	private static int Count<T>(T[,] array, T value)
	{
		int count = 0;
		foreach (T item in array)
		{
			if (EqualityComparer<T>.Default.Equals(item, value)) ++count;
		}
		return count;
	}

	private static void Exchange<T>(T[,] array, int row, int column, int otherRow, int otherColumn)
	{
		ref T first = ref array[row, column];
		ref T second = ref array[otherRow, otherColumn];
		T temp = first;
		first = second;
		second = temp;
	}

	private static string Kind<T>(T[,] array) where T : struct
	{
		T first = array[0, 0];
		return typeof(T).Name + "/" + array.GetType().Name + "/" + first.GetType().Name + "/" + array.Length;
	}

	private static void Generics()
	{
		int[,] sevens = Filled(2, 3, 7);
		string[,] texts = Filled(2, 2, "t");
		Particle[,] particles = Filled(1, 2, new Particle(3, 0.5, 1, 2, 4));
		sevens[1, 1] = 8;
		texts[0, 1] = "u";
		particles[0, 1].Id = 4;
		Console.WriteLine(Text(sevens) + " " + Text(texts) + " " + Text(particles));
		Console.WriteLine(Count(sevens, 7) + " " + Count(texts, "t") + " " + Count(texts, "v") + " " + Count(new double[3, 3], 0.0));

		Exchange(sevens, 0, 0, 1, 1);
		Exchange(texts, 0, 0, 0, 1);
		Exchange(particles, 0, 0, 0, 1);
		Console.WriteLine(Text(sevens) + " " + Text(texts) + " " + Text(particles));

		long[,,] sums = Created(2, 2, 2, (i, j, k) => (long)i * 100 + j * 10 + k);
		string[,,] labels = Created(1, 2, 2, (i, j, k) => "" + i + j + k);
		Handle[,,] handles = Created(2, 1, 2, (i, j, k) => new Handle(i + j + k));
		Console.WriteLine(Text(sums) + " " + Text(labels) + " " + handles[1, 0, 1].Value + " " + Shape(handles));
		Console.WriteLine(Kind(sevens) + " " + Kind(new Handle[1, 1]) + " " + Kind(particles));

		var numbers = new Grid<int>(2, 3);
		numbers.Fill(4);
		numbers[1, 2] = 9;
		numbers.At(0, 0) += 10;
		++numbers.At(1, 0);
		Console.WriteLine(numbers.Describe() + " " + numbers[0, 0] + " " + numbers.Cells.Length);

		var strings = new Grid<string>(2, 2);
		strings[0, 1] = "x";
		strings.At(1, 0) = "y";
		strings.At(1, 0) += strings[0, 1];
		Console.WriteLine(strings.Describe() + " " + (strings[0, 0] == null) + " " + strings.Cells.GetType().Name);

		var tags = new Grid<Tagged>(1, 2);
		tags.At(0, 1).Name = "tag";
		tags.At(0, 1).Value = 12;
		tags[0, 0] = new Tagged { Value = tags[0, 1].Value * 2 };
		Console.WriteLine(tags.Describe() + " " + tags.Rows + " " + tags.Columns);
	}

	// ---- System.Array, System.Buffer ----

	private static void Library()
	{
		int[,] grid = { { 1, 2, 3 }, { 4, 5, 6 } };

		var clone = (int[,])grid.Clone();
		clone[0, 0] = 100;
		Console.WriteLine(Text(clone) + " " + Text(grid) + " " + Shape(clone) + " " + ReferenceEquals(clone, grid) + " " + clone.GetType().Name);

		string[,,] names = new string[1, 2, 2];
		names[0, 1, 0] = "kept";
		var namesClone = (string[,,])names.Clone();
		names[0, 1, 0] = "changed";
		namesClone[0, 0, 1] = "added";
		Console.WriteLine(Text(namesClone) + " " + Text(names) + " " + Shape(namesClone));

		object copy = ((ICloneable)grid).Clone();
		Console.WriteLine((copy is int[,]) + " " + ((int[,])copy)[1, 2]);

		// one index: the elements in row major order
		Array.Clear(clone, 1, 3);
		Console.WriteLine(Text(clone));
		Array.Clear(clone);
		Console.WriteLine(Text(clone));
		Array.Clear(namesClone, 0, namesClone.Length);
		Console.WriteLine(Text(namesClone));

		var target = new int[2, 3];
		Array.Copy(grid, target, 4);
		Console.WriteLine(Text(target));
		Array.Copy(grid, 1, target, 3, 3);
		Console.WriteLine(Text(target));
		var reshaped = new int[3, 2];
		Array.Copy(grid, reshaped, grid.Length);
		Console.WriteLine(Text(reshaped));
		Array.Copy(names, namesClone, 4);
		Console.WriteLine(Text(namesClone));

		var flat = new int[6];
		Buffer.BlockCopy(grid, 0, flat, 0, Buffer.ByteLength(grid));
		Console.WriteLine(flat[0] + " " + flat[3] + " " + flat[5] + " " + Buffer.ByteLength(grid) + " " + Buffer.ByteLength(new double[2, 2, 2]));
		flat[4] = 50;
		Buffer.BlockCopy(flat, 3 * sizeof(int), target, 0, 3 * sizeof(int));
		Console.WriteLine(Text(target));

		try
		{
			Array.Copy(grid, flat, 6);
			Console.WriteLine("copied");
		}
		catch (RankException)
		{
			Console.WriteLine("RankException");
		}

		try
		{
			grid.CopyTo(flat, 0);
			Console.WriteLine("copied");
		}
		catch (RankException)
		{
			Console.WriteLine("RankException");
		}

		try
		{
			Array.Reverse((Array)grid);
			Console.WriteLine("reversed");
		}
		catch (RankException)
		{
			Console.WriteLine("RankException");
		}

		try
		{
			Array.Copy(grid, new string[2, 3], 6);
			Console.WriteLine("copied");
		}
		catch (ArrayTypeMismatchException)
		{
			Console.WriteLine("ArrayTypeMismatchException");
		}
	}

	// ---- types ----

	private static string Describe(object value)
	{
		string text = "";
		if (value is int[]) text += "int[] ";
		if (value is int[,]) text += "int[,] ";
		if (value is int[,,]) text += "int[,,] ";
		if (value is long[,]) text += "long[,] ";
		if (value is string[,]) text += "string[,] ";
		if (value is Handle[,]) text += "Handle[,] ";
		if (value is int[][,]) text += "int[][,] ";
		if (value is int[,][]) text += "int[,][] ";
		if (value is Array) text += "Array ";
		if (value is ICloneable) text += "ICloneable ";
		if (value is ValueType) text += "ValueType ";
		return text + "(" + value.GetType().Name + ")";
	}

	private static string CastTo<T>(object value) where T : class
	{
		try
		{
			T result = (T)value;
			return "ok";
		}
		catch (InvalidCastException)
		{
			return "InvalidCastException";
		}
	}

	private static void Types()
	{
		object[] values =
		{
			new int[2], new int[2, 3], new int[1, 2, 3], new long[1, 1], new string[2, 2], new Handle[1, 4],
			new int[2][,], new int[1, 1][], 5
		};
		foreach (object value in values) Console.WriteLine(Describe(value));

		object grid = new int[2, 3];
		var typed = grid as int[,];
		var wrong = grid as int[,,];
		var vector = grid as int[];
		var asArray = grid as Array;
		Console.WriteLine((typed != null) + " " + (wrong == null) + " " + (vector == null) + " " + (asArray != null) + " " + typed![1, 2] + " " + asArray!.Rank);
		Console.WriteLine(CastTo<int[,]>(grid) + " " + CastTo<int[]>(grid) + " " + CastTo<int[,,]>(grid) + " " + CastTo<uint[,]>(new string[1, 1]) + " " + CastTo<Array>(grid) + " " + CastTo<string[,]>(new string[1, 1]));

		int[,] numbers = (int[,])grid;
		numbers[1, 2] = 12;
		Console.WriteLine(((int[,])grid)[1, 2] + " " + ReferenceEquals(numbers, grid));

		Type type = grid.GetType();
		Console.WriteLine(type.Name + " " + type.FullName + " " + type + " " + grid);
		Console.WriteLine(type.IsArray + " " + type.GetArrayRank() + " " + type.GetElementType()!.Name + " " + type.BaseType!.Name + " " + type.IsValueType + " " + type.IsSZArray + " " + typeof(int[]).IsSZArray + " " + typeof(int[]).GetArrayRank());
		Console.WriteLine((type == typeof(int[,])) + " " + (type == typeof(int[])) + " " + (type == typeof(int[,,])) + " " + (typeof(int[,]) == typeof(uint[,])) + " " + (new int[5, 5].GetType() == type));
		Console.WriteLine(typeof(string[,,]).Name + " " + typeof(Particle[,]).FullName + " " + typeof(double[,,,]).Name + " " + typeof(double[,,,]).GetArrayRank() + " " + new Tagged[1, 1, 1].GetType().Name);
		Console.WriteLine(typeof(int[][,]).FullName + " " + typeof(int[,][]).FullName + " " + typeof(int[][,]).GetArrayRank() + " " + typeof(int[][,]).GetElementType()!.Name
			+ " " + typeof(int[,][]).GetArrayRank() + " " + typeof(int[,][]).GetElementType()!.Name);
		Console.WriteLine(new Grid<Handle>(1, 1).Cells.GetType().FullName + " " + new List<int>[1, 2].GetType().Name);

		var four = new byte[2, 3, 2, 2];
		four[1, 2, 1, 1] = 200;
		four[0, 0, 0, 1] = (byte)(four[1, 2, 1, 1] / 2);
		int total = 0;
		foreach (byte value in four) total += value;
		Console.WriteLine(Shape(four) + " " + total + " " + four[1, 2, 1, 1] + " " + four.GetUpperBound(3) + " " + four.GetType().Name);
	}

	// ---- the non generic collection interfaces ----

	private static string Enumerate(IEnumerable values)
	{
		string text = "";
		foreach (object? value in values) text += (value ?? "null") + ",";
		return text;
	}

	private static void Collections()
	{
		int[,] grid = { { 1, 2, 3 }, { 4, 5, 6 } };
		string[,,] names = new string[1, 2, 2];
		names[0, 0, 1] = "b";
		names[0, 1, 0] = "c";
		var particles = new Particle[2, 1];
		particles[1, 0].Id = 5;

		object boxed = grid;
		Console.WriteLine((boxed is IEnumerable) + " " + (boxed is ICollection) + " " + (boxed is IList) + " " + (boxed is IEnumerable<int>) + " " + (boxed is IList<int>) + " " + (boxed is IReadOnlyList<int>));
		Console.WriteLine(Enumerate(grid) + " " + Enumerate(names) + " " + Enumerate(particles) + " " + Enumerate(new double[0, 3]) + " " + Enumerate(new long[2, 1, 2, 1]));

		// what foreach does with an expression of type Array
		Array array = names;
		string text = "";
		foreach (object? item in array) text += (item ?? "-") + ";";
		IEnumerator enumerator = grid.GetEnumerator();
		int sum = 0;
		while (enumerator.MoveNext()) sum += (int)enumerator.Current!;
		enumerator.Reset();
		Console.WriteLine(text + " " + sum + " " + enumerator.MoveNext() + " " + enumerator.Current);

		var collection = (ICollection)boxed;
		var list = (IList)boxed;
		Console.WriteLine(collection.Count + " " + collection.IsSynchronized + " " + ReferenceEquals(collection.SyncRoot, grid) + " " + list.IsFixedSize + " " + list.IsReadOnly);
		Console.WriteLine(Try(() => { object? value = list[0]; }) + " " + Try(() => list[0] = 1) + " " + Try(() => list.Contains(1)) + " " + Try(() => list.IndexOf(1))
			+ " " + Try(() => list.Add(1)) + " " + Try(() => list.Insert(0, 1)) + " " + Try(() => list.Remove(1)) + " " + Try(() => list.RemoveAt(0)));
		Console.WriteLine(Try(() => collection.CopyTo(new int[6], 0)) + " " + Try(() => collection.CopyTo(new int[2, 3], 0)));

		list.Clear();
		Console.WriteLine(Text(grid));

		// single dimensional arrays are the same interfaces
		object vector = new[] { 7, 8, 9 };
		var vectorList = (IList)vector;
		Console.WriteLine(Enumerate((IEnumerable)vector) + " " + ((ICollection)vector).Count + " " + vectorList[1] + " " + vectorList.IndexOf(9) + " " + vectorList.Contains(5) + " " + Enumerate((Array)vector));
	}

	// ---- dimensions without elements ----

	private static void Empty()
	{
		var none = new int[0, 5];
		var alsoNone = new string[3, 0];
		var nothing = new double[0, 0, 0];
		var middle = new Particle[2, 0, 3];
		Console.WriteLine(Shape(none) + " " + Shape(alsoNone) + " " + Shape(nothing) + " " + Shape(middle));
		Console.WriteLine(none.GetUpperBound(0) + " " + none.GetUpperBound(1) + " " + alsoNone.GetUpperBound(1) + " " + middle.GetUpperBound(2));

		int count = 0;
		foreach (int value in none) ++count;
		foreach (string value in alsoNone) ++count;
		foreach (double value in nothing) ++count;
		foreach (Particle value in middle) ++count;
		Console.WriteLine(count + " " + Text(none) + " " + Text(alsoNone) + " " + Text(middle));

		var clone = (string[,])alsoNone.Clone();
		Array.Clear(none);
		Array.Copy(none, new int[0, 5], 0);
		Console.WriteLine(Shape(clone) + " " + ReferenceEquals(clone, alsoNone) + " " + Buffer.ByteLength(none) + " " + clone.GetType().Name);

		int zero = 0;
		var dynamic = new long[zero + 1, zero, zero + 2];
		Console.WriteLine(Shape(dynamic));
	}

	// ---- exceptions ----

	private static string Try(Action action)
	{
		try
		{
			action();
			return "none";
		}
		catch (Exception exception)
		{
			return exception.GetType().Name;
		}
	}

	private static int indexErrors;
	private static int indexTests;

	/// <summary>An access with an index out of range, which only throws when the program was compiled with bounds checks.</summary>
	private static void OutOfRange(bool boundsChecked, string name, Action action)
	{
		++indexTests;
		if (!boundsChecked)
		{
			++indexErrors;
			return;
		}

		string result = Try(action);
		if (result == "IndexOutOfRangeException") ++indexErrors;
		else Console.WriteLine("no IndexOutOfRangeException: " + name + " " + result);
	}

	private static void Exceptions()
	{
		int minus = -1;
		int big = int.MaxValue;
		Console.WriteLine(Try(() => { var a = new int[minus, 3]; }) + " " + Try(() => { var a = new int[3, minus]; }) + " " + Try(() => { var a = new string[2, minus, 2]; })
			+ " " + Try(() => { var a = new Particle[minus, minus]; }) + " " + Try(() => { var a = new int[0, minus]; }) + " " + Try(() => { var a = Filled(2, minus, "x"); }));
		Console.WriteLine(Try(() => { var a = new long[big, big]; }) + " " + Try(() => { var a = new byte[65536, 65536]; }) + " " + Try(() => { var a = new byte[big, big, minus]; })
			+ " " + Try(() => { var a = new byte[minus, big, big]; }) + " " + Try(() => { var a = new byte[big, 0, big]; }) + " " + Try(() => { var a = new Particle[big, 2, 3]; }));

		int[,]? missing = null;
		string[,,]? missingNames = null;
		Console.WriteLine(Try(() => { int value = missing![0, 0]; }) + " " + Try(() => missing![0, 0] = 1) + " " + Try(() => { ref int value = ref missing![1, 1]; })
			+ " " + Try(() => { int length = missing!.Length; }) + " " + Try(() => { int length = missing!.GetLength(0); }) + " " + Try(() => missingNames![0, 0, 0] = "x")
			+ " " + Try(() => { foreach (int value in missing!) { } }));

		var grid = new int[2, 3];
		var block = new int[2, 3, 4];
		int[] vector = new int[4];
		Console.WriteLine(Try(() => grid.GetLength(2)) + " " + Try(() => grid.GetLength(-1)) + " " + Try(() => grid.GetUpperBound(2)) + " " + Try(() => grid.GetLowerBound(5))
			+ " " + Try(() => block.GetLength(3)) + " " + Try(() => block.GetLength(2)) + " " + Try(() => vector.GetLength(1)) + " " + Try(() => vector.GetUpperBound(-1)) + " " + Try(() => vector.GetLength(0)));
		Console.WriteLine(Try(() => Array.Clear(grid, 4, 3)) + " " + Try(() => Array.Clear(grid, 4, 2)) + " " + Try(() => Array.Clear(missing!)));

		// An index that is out of range in its dimension but still inside of the array tells whether the program
		// was compiled with bounds checks ('IL2X.CLI test --remove-bounds-checks' removes them); without them
		// the accesses further below would read and write memory that does not belong to the arrays, so they
		// are skipped then.
		var probe = new int[2, 2];
		int column = 2;
		bool boundsChecked = Try(() => probe[0, column] = 0) == "IndexOutOfRangeException";

		// Single dimensional arrays tell the same (the element in front of the first one is still inside of the
		// array object, so reading it does no harm): both kinds of arrays have to agree, or the checks of
		// the multi-dimensional ones are missing.
		bool vectorChecked = Try(() => { int value = vector[minus]; }) == "IndexOutOfRangeException";
		if (boundsChecked != vectorChecked) Console.WriteLine("bounds checks: " + boundsChecked + " for int[,] but " + vectorChecked + " for int[]");

		// the value is computed before the index is checked
		calls = 0;
		string late = Try(() => probe[0, Next() + 1] = Next());
		Console.WriteLine(calls + " " + (late == (boundsChecked ? "IndexOutOfRangeException" : "none")));

		var particles = new Particle[2, 2];
		var names = new string[2, 2, 2];
		var none = new int[0, 5];
		var alsoNone = new string[3, 0];
		var numbers = new Grid<int>(2, 2);
		int low = int.MinValue;

		OutOfRange(boundsChecked, "get [-1,0]", () => { int value = grid[minus, 0]; });
		OutOfRange(boundsChecked, "get [2,0]", () => { int value = grid[2, 0]; });
		OutOfRange(boundsChecked, "get [0,-1]", () => { int value = grid[0, minus]; });
		OutOfRange(boundsChecked, "get [0,3]", () => { int value = grid[0, 3]; });
		OutOfRange(boundsChecked, "get [1,4]", () => { int value = grid[1, 4]; });
		OutOfRange(boundsChecked, "get [min,min]", () => { int value = grid[low, low]; });
		OutOfRange(boundsChecked, "get [max,0]", () => { int value = grid[big, 0]; });
		OutOfRange(boundsChecked, "set [2,2]", () => grid[2, 2] = 1);
		OutOfRange(boundsChecked, "set [1,3]", () => grid[1, 3] = 1);
		OutOfRange(boundsChecked, "set [-1,-1]", () => grid[minus, minus] = 1);
		OutOfRange(boundsChecked, "add [0,3]", () => grid[0, 3] += 1);
		OutOfRange(boundsChecked, "ref [2,0]", () => { ref int value = ref grid[2, 0]; });
		OutOfRange(boundsChecked, "ref [0,-1]", () => { ref int value = ref grid[0, minus]; });
		OutOfRange(boundsChecked, "get [2,0,0]", () => { int value = block[2, 0, 0]; });
		OutOfRange(boundsChecked, "get [0,3,0]", () => { int value = block[0, 3, 0]; });
		OutOfRange(boundsChecked, "get [0,0,4]", () => { int value = block[0, 0, 4]; });
		OutOfRange(boundsChecked, "get [-1,0,0]", () => { int value = block[minus, 0, 0]; });
		OutOfRange(boundsChecked, "set [0,-1,0]", () => block[0, minus, 0] = 1);
		OutOfRange(boundsChecked, "set [1,2,-1]", () => block[1, 2, minus] = 1);
		OutOfRange(boundsChecked, "ref [1,2,4]", () => { ref int value = ref block[1, 2, 4]; });
		OutOfRange(boundsChecked, "struct [0,2]", () => particles[0, 2].Id = 1);
		OutOfRange(boundsChecked, "struct [2,0]", () => particles[2, 0].Grow());
		OutOfRange(boundsChecked, "struct get [1,2]", () => { Particle value = particles[1, 2]; });
		OutOfRange(boundsChecked, "string [0,0,2]", () => names[0, 0, 2] = "x");
		OutOfRange(boundsChecked, "string [0,2,0]", () => { string value = names[0, 2, 0]; });
		OutOfRange(boundsChecked, "string [2,0,0]", () => names[2, 0, 0] += "x");
		OutOfRange(boundsChecked, "empty [0,0]", () => { int value = none[0, 0]; });
		OutOfRange(boundsChecked, "empty [0,4]", () => none[0, 4] = 1);
		OutOfRange(boundsChecked, "empty [2,0]", () => alsoNone[2, 0] = "x");
		OutOfRange(boundsChecked, "generic [2,0]", () => numbers[2, 0] = 1);
		OutOfRange(boundsChecked, "generic [0,2]", () => { int value = numbers[0, 2]; });
		OutOfRange(boundsChecked, "generic ref [1,2]", () => numbers.At(1, 2) = 1);
		OutOfRange(boundsChecked, "generic method", () => Exchange(new string[1, 1], 0, 0, 0, 1));
		Console.WriteLine(indexErrors + " of " + indexTests + " " + Text(grid));
	}

	// ---- garbage collection ----

	private static void Churn(int round)
	{
		for (int i = 0; i != 100; ++i)
		{
			var junk = new string[8, 8];
			junk[i % 8, 3] = "junk" + i + round;
			var more = new Tagged[2, 3, 4];
			more[1, 2, 3].Extra = junk;
			var bytes = new byte[16, 16, 4];
			bytes[15, 15, 3] = 1;
		}
	}

	private static void Collection()
	{
		var names = new string[4, 5];
		var tagged = new Tagged[3, 3, 2];
		var numbers = new long[6, 7];
		var arrays = new int[2, 2][,];
		for (int i = 0; i != 4; ++i)
		{
			for (int j = 0; j != 5; ++j) names[i, j] = "n" + (i * 5 + j);
		}
		for (int i = 0; i != 3; ++i)
		{
			for (int j = 0; j != 3; ++j)
			{
				for (int k = 0; k != 2; ++k)
				{
					int n = i * 6 + j * 2 + k;
					tagged[i, j, k] = new Tagged { Name = "t" + n, Value = n, Extra = new int[,] { { n, n + 1 } } };
				}
			}
		}
		for (int i = 0; i != 6; ++i)
		{
			for (int j = 0; j != 7; ++j) numbers[i, j] = (long)i << 40 | (uint)j;
		}
		for (int i = 0; i != 2; ++i)
		{
			for (int j = 0; j != 2; ++j) arrays[i, j] = new int[i + 1, j + 1];
		}
		arrays[1, 1][1, 1] = 11;

		for (int round = 0; round != 10; ++round)
		{
			Churn(round);
			GC.Collect();
		}

		bool intact = true;
		for (int i = 0; i != 4; ++i)
		{
			for (int j = 0; j != 5; ++j)
			{
				if (names[i, j] != "n" + (i * 5 + j)) intact = false;
			}
		}
		for (int i = 0; i != 3; ++i)
		{
			for (int j = 0; j != 3; ++j)
			{
				for (int k = 0; k != 2; ++k)
				{
					int n = i * 6 + j * 2 + k;
					Tagged item = tagged[i, j, k];
					if (item.Name != "t" + n || item.Value != n || !(item.Extra is int[,] extra) || extra[0, 0] != n || extra[0, 1] != n + 1) intact = false;
				}
			}
		}
		for (int i = 0; i != 6; ++i)
		{
			for (int j = 0; j != 7; ++j)
			{
				if (numbers[i, j] != ((long)i << 40 | (uint)j)) intact = false;
			}
		}
		Console.WriteLine(intact + " " + arrays[1, 1][1, 1] + " " + Shape(arrays[1, 0]) + " " + Shape(arrays[0, 1]) + " " + names[3, 4] + " " + tagged[2, 2, 1]);
	}

	private static int Main()
	{
		Basics();
		Structs();
		References();
		Pointers();
		Initializers();
		Members();
		Generics();
		Library();
		Types();
		Collections();
		Empty();
		Exceptions();
		Collection();
		return 17;
	}
}
