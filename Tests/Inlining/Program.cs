using System;
using System.Runtime.CompilerServices;

// Method inlining: a call that is replaced by the body of the method must behave exactly like the call.
internal struct Vec3
{
	public float X, Y, Z;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vec3(float x, float y, float z)
	{
		X = x;
		Y = y;
		Z = z;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vec3 operator *(Vec3 a, float b) => new Vec3(a.X * b, a.Y * b, a.Z * b);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public float LengthSquared() => Dot(this, this);

	// changes its own copy of the argument and the value it is called on
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Scale(float factor)
	{
		factor *= 2f;
		X *= factor;
		Y *= factor;
		Z *= factor;
	}
}

internal class Counter
{
	private int count;

	public int Count
	{
		get => count;
		set => count = value;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int Constant() => 42;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Add(int amount)
	{
		if (amount < 0) return;
		count += amount;
	}

	public virtual int Twice() => count * 2;
}

internal static class Tracker
{
	public static int Value;

	static Tracker()
	{
		Program.Log("Tracker initialized");
		Value = 100;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Next() => ++Value;
}

internal static class Program
{
	private static int s_seed = 7;

	public static void Log(string message) => Console.WriteLine(message);

	private static void Print(string label, int value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, float value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	// has side effects, so the order of evaluation shows
	private static int Next()
	{
		s_seed = s_seed * 3 + 1;
		Console.Write("[");
		Console.Write(s_seed);
		Console.Write("]");
		return s_seed;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int Combine(int a, int b) => a * 1000 + b;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int Clamp(int value, int low, int high)
	{
		if (value < low) return low;
		if (value > high) return high;
		return value;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int SumTo(int count)
	{
		int sum = 0;
		for (int i = 1; i <= count; ++i) sum += i;
		return sum;
	}

	// the parameter is the method's own variable
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int CountDown(int value)
	{
		int steps = 0;
		while (value > 0)
		{
			value -= 3;
			++steps;
		}
		return steps;
	}

	// locals start out zeroed on every call, also when the call became part of a loop
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static unsafe int FreshLocal(int add)
	{
		int local;
		int* pointer = &local;
		*pointer += add;
		return local;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void Swap(ref int a, ref int b)
	{
		int temp = a;
		a = b;
		b = temp;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static bool TryHalve(int value, out int half)
	{
		half = value / 2;
		return (value & 1) == 0;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static T Pick<T>(bool first, T a, T b) => first ? a : b;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int Factorial(int n) => n <= 1 ? 1 : n * Factorial(n - 1);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static bool IsEven(int n) => n == 0 || IsOdd(n - 1);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static bool IsOdd(int n) => n != 0 && IsEven(n - 1);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int CheckedDivide(int a, int b)
	{
		if (b == 0) throw new InvalidOperationException("division by zero");
		return a / b;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int Outer(int value) => Middle(value + 1) * 2;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int Middle(int value) => Inner(value + 1) + Inner(value + 2);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int Inner(int value) => value * value;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int NotInlined(int value) => value + 1;

	private static void Values()
	{
		Log("-- values --");
		Print("Combine", Combine(3, 4));
		Print("Clamp low", Clamp(-5, 0, 10));
		Print("Clamp high", Clamp(50, 0, 10));
		Print("Clamp inside", Clamp(5, 0, 10));
		Print("SumTo", SumTo(10));
		Print("CountDown", CountDown(10));
		Print("Outer", Outer(1));
		Print("NotInlined", NotInlined(1));
		Print("Pick int", Pick(true, 1, 2));
		Console.WriteLine("Pick string = " + Pick(false, "a", "b"));

		int unchanged = 10;
		Print("CountDown again", CountDown(unchanged));
		Print("argument", unchanged);

		// the result is not used
		Combine(1, 2);
		SumTo(3);
	}

	private static void EvaluationOrder()
	{
		Log("-- evaluation order --");
		int combined = Combine(Next(), Next());
		Console.WriteLine();
		Print("combined", combined);

		int mixed = Next() + Clamp(Next(), 0, 50) * Next();
		Console.WriteLine();
		Print("mixed", mixed);

		int nested = Combine(Clamp(Next(), 0, 5), Combine(Next(), Next()));
		Console.WriteLine();
		Print("nested", nested);
	}

	private static void Loops()
	{
		Log("-- loops --");
		int total = 0;
		for (int i = 0; i != 5; ++i) total += FreshLocal(i);
		Print("fresh locals", total);

		int clamped = 0;
		for (int i = -3; i != 8; ++i) clamped += Clamp(i, 0, 4);
		Print("clamped", clamped);

		int sums = 0;
		for (int i = 0; i != 6; ++i) sums += SumTo(i);
		Print("sums", sums);
	}

	private static void References()
	{
		Log("-- references --");
		int a = 1, b = 2;
		Swap(ref a, ref b);
		Print("a", a);
		Print("b", b);

		int[] numbers = { 10, 20, 30 };
		Swap(ref numbers[0], ref numbers[2]);
		Print("numbers[0]", numbers[0]);
		Print("numbers[2]", numbers[2]);

		if (TryHalve(10, out int half)) Print("half of 10", half);
		if (!TryHalve(7, out half)) Print("half of 7", half);
	}

	private static void Structs()
	{
		Log("-- structs --");
		var a = new Vec3(1f, 2f, 3f);
		var b = new Vec3(0.5f, 0.25f, 0.125f);
		var c = (a + b) * 2f - a;
		Print("c.X", c.X);
		Print("c.Y", c.Y);
		Print("c.Z", c.Z);
		Print("Dot", Vec3.Dot(a, b));
		Print("LengthSquared", (a - b).LengthSquared());

		float factor = 1.5f;
		a.Scale(factor);
		Print("scaled X", a.X);
		Print("scaled Z", a.Z);
		Print("factor", factor);

		Vec3 sum = default;
		for (int i = 0; i != 4; ++i) sum = sum + new Vec3(i, i * 2, i * 3) * 0.5f;
		Print("sum.X", sum.X);
		Print("sum.Y", sum.Y);
		Print("sum.Z", sum.Z);
	}

	private static void Objects()
	{
		Log("-- objects --");
		var counter = new Counter();
		counter.Count = 5;
		counter.Add(3);
		counter.Add(-100);
		Print("Count", counter.Count);
		Print("Constant", counter.Constant());
		Print("Twice", counter.Twice());

		// calling through a null reference fails, also when the method never touches the object
		Counter? missing = s_seed < 0 ? counter : null;
		try
		{
			Print("unreachable", missing!.Constant());
		}
		catch (NullReferenceException)
		{
			Log("null receiver");
		}
		try
		{
			missing!.Add(1);
			Log("unreachable");
		}
		catch (NullReferenceException)
		{
			Log("null receiver again");
		}
	}

	private static void Exceptions()
	{
		Log("-- exceptions --");
		int result = 0;
		try
		{
			result = CheckedDivide(100, 7);
			result += CheckedDivide(result, s_seed - s_seed);
			Log("unreachable");
		}
		catch (InvalidOperationException exception)
		{
			Log("caught: " + exception.Message);
		}
		finally
		{
			result += Clamp(result, 0, 5);
		}
		Print("result", result);

		int handled = 0;
		for (int i = 0; i != 4; ++i)
		{
			try
			{
				handled += CheckedDivide(12, i);
			}
			catch (InvalidOperationException)
			{
				handled += Combine(1, i);
			}
		}
		Print("handled", handled);
	}

	private static void Recursion()
	{
		Log("-- recursion --");
		Print("Factorial", Factorial(10));
		Console.WriteLine(IsEven(10) ? "10 is even" : "10 is odd");
		Console.WriteLine(IsOdd(7) ? "7 is odd" : "7 is even");
	}

	private static void StaticConstructors()
	{
		Log("-- static constructors --");
		Log("before");
		Print("Next", Tracker.Next());
		Print("Next", Tracker.Next());
		Print("Value", Tracker.Value);
	}

	private static void Delegates()
	{
		Log("-- delegates --");
		Func<int, int, int> combine = Combine;
		Print("through a delegate", combine(5, 6));
	}

	private static int Main()
	{
		Values();
		EvaluationOrder();
		Loops();
		References();
		Structs();
		Objects();
		Exceptions();
		Recursion();
		StaticConstructors();
		Delegates();
		return 0;
	}
}
