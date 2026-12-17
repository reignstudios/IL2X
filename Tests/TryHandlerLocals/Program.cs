using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

// What a handler sees of the variables of its method. A handler runs after the stack was unwound to its method,
// and every variable it reads has to have the value the method last gave it, wherever that was: before the
// protected region, inside it, in a loop around it, in another handler. Parameters, locals of every kind and the
// temporaries the C# compiler makes (lock, foreach, using) are all read here by catch blocks, filters, finally
// blocks and the code after them.
//
// The values come from parameters and from methods that are not inlined, so that nothing is known at compile
// time, and exceptions are thrown by a called method as well as by a check in the method itself (index, null,
// division, cast, overflow).
internal static class Program
{
	private struct Pair
	{
		public int A;
		public long B;
		public Pair(int a, long b) { A = a; B = b; }
		public override string ToString() => A + "/" + B;
	}

	private struct Named
	{
		public string Name;
		public int[] Values;
		public int Count;
	}

	private enum Color { Red = 1, Green = 2, Blue = 4 }

	private sealed class Resource : IDisposable
	{
		private readonly List<string> log;
		private readonly string name;
		public Resource(List<string> log, string name) { this.log = log; this.name = name; log.Add("open " + name); }
		public void Dispose() => log.Add("close " + name);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Id(int value) => value;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void ThrowIf(bool condition, string message)
	{
		if (condition) throw new InvalidOperationException(message);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Deep(int depth, int failAt)
	{
		if (depth == failAt) throw new ArgumentException("deep " + depth);
		if (depth == 0) return 1;
		return Deep(depth - 1, failAt) + 1;
	}

	// ---- written before the region, read in the handler ----

	private static int BeforeRegionCatch(int seed)
	{
		int a = seed * 3 + 1;
		long b = (long)seed << 33;
		double c = seed / 4.0;
		string d = "s" + seed;
		try
		{
			ThrowIf(seed > 0, "x");
			return -1;
		}
		catch (InvalidOperationException)
		{
			return a + (int)(b >> 33) + (int)(c * 4) + d.Length;
		}
	}

	private static string BeforeRegionFinally(int seed)
	{
		int a = Id(seed) + 5;
		string text = "t" + a;
		string result = "";
		try
		{
			try
			{
				ThrowIf(seed > 0, "y");
			}
			finally
			{
				result = text + ":" + a;
			}
		}
		catch (InvalidOperationException e)
		{
			result += ":" + e.Message + ":" + a;
		}
		return result;
	}

	// ---- written before the region, read after it, and the handler does not touch it ----

	private static string AfterRegion(int seed)
	{
		int a = Id(seed) * 9;
		string s = "v" + a;
		long big = (long)a << 40;
		decimal money = seed * 1.5m;
		Pair pair = new Pair(a, big);
		int[] array = { a, a + 1 };
		try
		{
			ThrowIf(seed > 0, "q");
		}
		catch (InvalidOperationException)
		{
		}
		return a + " " + s + " " + (big >> 40) + " " + money + " " + pair + " " + array[1];
	}

	private static int AfterRegionInLoop(int n)
	{
		int total = 0;
		for (int i = 0; i < n; ++i)
		{
			int square = i * i;
			int cube = square * i;
			try
			{
				ThrowIf((i & 1) == 0, "even");
				total += 1;
			}
			catch (InvalidOperationException)
			{
				total += 1000;
			}
			finally
			{
				total += square;
			}
			total += cube;
		}
		return total;
	}

	// ---- written inside the region before the exception ----

	private static string InsideRegion(int seed)
	{
		int a = 0;
		float f = 0;
		bool flag = false;
		char ch = '?';
		object? box = null;
		try
		{
			a = Id(seed) * 2;
			f = seed + 0.5f;
			flag = seed > 1;
			ch = (char)('a' + seed);
			box = seed;
			ThrowIf(true, "z");
			a = -1;
		}
		catch (InvalidOperationException)
		{
			return a + " " + f + " " + flag + " " + ch + " " + box;
		}
		return "no";
	}

	// ---- read through a reference: the handler does not name the variable ----

	private static string ThroughRefLocals(int seed)
	{
		bool flag = false;
		char ch = '?';
		short small = -1;
		long big = -1;
		double real = -1;
		ref bool flagRef = ref flag;
		ref char chRef = ref ch;
		ref short smallRef = ref small;
		ref long bigRef = ref big;
		ref double realRef = ref real;
		try
		{
			flag = seed > 1;
			ch = (char)('a' + seed);
			small = (short)(seed * 100);
			big = (long)seed << 40;
			real = seed / 8.0;
			ThrowIf(true, "r");
		}
		catch (InvalidOperationException)
		{
			return flagRef + " " + chRef + " " + smallRef + " " + bigRef + " " + realRef;
		}
		return "no";
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static string Show(ref bool flag, ref char ch, ref short small, in long big, in double real) =>
		flag + " " + ch + " " + small + " " + big + " " + real;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Set(out bool flag, out char ch, out short small, out long big, out double real, int seed)
	{
		flag = seed > 1;
		ch = (char)('a' + seed);
		small = (short)(seed * 100);
		big = (long)seed << 40;
		real = seed / 8.0;
	}

	private static string ThroughCalls(int seed)
	{
		bool flag = false;
		char ch = '?';
		short small = -1;
		long big = -1;
		double real = -1;
		try
		{
			Set(out flag, out ch, out small, out big, out real, seed);
			ThrowIf(true, "c");
		}
		catch (InvalidOperationException)
		{
			return Show(ref flag, ref ch, ref small, in big, in real);
		}
		return "no";
	}

	private static unsafe string ThroughPointers(int seed)
	{
		int number = -1;
		byte small = 0;
		int* numberPointer = &number;
		byte* smallPointer = &small;
		try
		{
			number = seed * 1000;
			small = (byte)(seed + 200);
			ThrowIf(true, "p");
		}
		catch (InvalidOperationException)
		{
			return *numberPointer + " " + *smallPointer;
		}
		return "no";
	}

	// ---- the exception is one the method raises itself, not one a call raises ----

	private static string OwnChecks(int[] data, int index, int divisor, object value)
	{
		string result = "";
		int step = 0;
		try
		{
			step = 1;
			int x = data[index];
			step = 2;
			int y = x / divisor;
			step = 3;
			string s = (string)value;
			step = 4;
			int z = checked(y * int.MaxValue);
			step = 5;
			result = s + z;
		}
		catch (IndexOutOfRangeException) { result = "index at " + step; }
		catch (DivideByZeroException) { result = "divide at " + step; }
		catch (InvalidCastException) { result = "cast at " + step; }
		catch (OverflowException) { result = "overflow at " + step; }
		return result + " (" + step + ")";
	}

	private static string NullCheck(int[]? data, Named? named, int seed)
	{
		int before = seed + 100;
		int inside = 0;
		try
		{
			inside = before * 2;
			return "length " + data!.Length + " " + named!.Value.Name.Length;
		}
		catch (NullReferenceException)
		{
			return "null " + before + " " + inside;
		}
		catch (InvalidOperationException)
		{
			return "no value " + before + " " + inside;
		}
	}

	// ---- loops ----

	private static string Loop(int n)
	{
		int sum = 0;
		int caught = 0;
		long last = -1;
		for (int i = 0; i < n; ++i)
		{
			int k = i * 7;
			try
			{
				ThrowIf(i % 3 == 0, "m");
				sum += k;
			}
			catch (InvalidOperationException)
			{
				sum += k + i;
				++caught;
				last = i;
			}
		}
		return sum + " " + caught + " " + last;
	}

	private static string LoopWithFinally(int n)
	{
		int entered = 0;
		int finished = 0;
		int skipped = 0;
		int i = 0;
		try
		{
			for (; i < n; ++i)
			{
				int twice = i * 2;
				try
				{
					++entered;
					if (i == 2) continue;
					if (twice == 12) break;
					ThrowIf(i == n - 1, "end");
				}
				finally
				{
					finished += twice;
					if (i == 2) ++skipped;
				}
			}
		}
		catch (InvalidOperationException e)
		{
			return e.Message + " " + entered + " " + finished + " " + skipped + " " + i;
		}
		return "left " + entered + " " + finished + " " + skipped + " " + i;
	}

	private static string Retry(int failures)
	{
		int attempts = 0;
		string trace = "";
		while (true)
		{
			try
			{
				++attempts;
				ThrowIf(attempts <= failures, "a" + attempts);
				break;
			}
			catch (InvalidOperationException e)
			{
				trace += e.Message + ";";
				if (attempts == 5) return trace + "gave up";
			}
		}
		return trace + "ok after " + attempts;
	}

	// ---- filters ----

	private static string Filter(int seed, int limit)
	{
		int before = seed * 11;
		int inside = 0;
		try
		{
			inside = seed + limit;
			ThrowIf(true, "f" + seed);
			return "no";
		}
		catch (InvalidOperationException e) when (before > limit && e.Message.Length == 2)
		{
			return "first " + before + " " + inside;
		}
		catch (InvalidOperationException) when (inside > 10)
		{
			return "second " + before + " " + inside;
		}
		catch (Exception)
		{
			return "third " + before + " " + inside;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool Count(ref int counter, bool answer)
	{
		++counter;
		return answer;
	}

	private static string FilterWrites(int seed)
	{
		int asked = seed;
		string result;
		try
		{
			try
			{
				ThrowIf(true, "w");
				result = "no";
			}
			catch (InvalidOperationException) when (Count(ref asked, false))
			{
				result = "inner";
			}
		}
		catch (InvalidOperationException) when (Count(ref asked, asked == seed + 1))
		{
			result = "outer " + asked;
		}
		return result + " " + asked;
	}

	// ---- nested regions ----

	private static string Nested(int seed)
	{
		int outer = seed + 1;
		int middle = 0;
		int inner = 0;
		string trace = "";
		try
		{
			middle = outer * 2;
			try
			{
				inner = middle * 2;
				try
				{
					ThrowIf(true, "n1");
				}
				catch (InvalidOperationException)
				{
					trace += "a" + inner;
					inner += 1;
					ThrowIf(true, "n2");
				}
				finally
				{
					trace += "b" + inner;
					middle += 1;
				}
			}
			catch (InvalidOperationException e)
			{
				trace += "c" + middle + e.Message;
				outer += 1;
				throw;
			}
			finally
			{
				trace += "d" + middle;
			}
		}
		catch (InvalidOperationException e)
		{
			trace += "e" + outer + inner + e.Message;
		}
		return trace + " " + outer + " " + middle + " " + inner;
	}

	private static string TwoRegions(int seed)
	{
		int first = 0;
		try
		{
			first = Id(seed) + 40;
			ThrowIf(seed == 1, "one");
		}
		catch (InvalidOperationException)
		{
			first += 1000;
		}

		int second = first * 2;
		try
		{
			ThrowIf(seed <= 2, "two");
			second = -1;
		}
		catch (InvalidOperationException)
		{
			return first + " " + second;
		}
		return "none " + first + " " + second;
	}

	private static string FromDeep(int depth, int failAt)
	{
		int before = depth * 10;
		int reached = 0;
		try
		{
			reached = Deep(depth, failAt);
			before = -1;
		}
		catch (ArgumentException e)
		{
			return e.Message + " " + before + " " + reached;
		}
		finally
		{
			before += 1;
		}
		return "returned " + before + " " + reached;
	}

	// ---- parameters ----

	private static string Parameters(int untouched, int changedBefore, int changedInside, string text, Pair pair, ref int byRef, out long result)
	{
		changedBefore += 7;
		result = 0;
		try
		{
			changedInside *= 3;
			pair.A += untouched;
			byRef += 1;
			result = pair.B + 1;
			ThrowIf(true, text);
			return "no";
		}
		catch (InvalidOperationException e)
		{
			result += 100;
			return untouched + " " + changedBefore + " " + changedInside + " " + text + " " + pair + " " + byRef + " " + e.Message;
		}
	}

	private sealed class Counter
	{
		private int value;
		public int Total;

		public string Add(int amount)
		{
			int old = value;
			try
			{
				value += amount;
				ThrowIf(value > 10, "too much");
				Total += amount;
				return "ok " + value;
			}
			catch (InvalidOperationException e)
			{
				value = old;
				return e.Message + " " + old + " " + amount + " " + Total;
			}
		}
	}

	private struct Meter
	{
		public int Reading;

		public string Raise(int amount)
		{
			int old = Reading;
			try
			{
				Reading += amount;
				ThrowIf(Reading > 5, "high");
				return "ok";
			}
			catch (InvalidOperationException)
			{
				return "was " + old + " is " + Reading;
			}
		}
	}

	private static string Generic<T>(T before, T inside, bool fail) where T : notnull
	{
		T kept = before;
		T current = before;
		try
		{
			current = inside;
			ThrowIf(fail, "g");
			return "ok " + current;
		}
		catch (InvalidOperationException)
		{
			return kept + " " + current;
		}
	}

	// ---- structs, references, arrays, enums ----

	private static string Kinds(int seed)
	{
		Pair pair = new Pair(seed, seed * 100L);
		Named named = default;
		int[] array = new int[4];
		Color color = Color.Red;
		int? maybe = null;
		Span<int> span = array;
		ref int slot = ref array[1];
		try
		{
			pair.B += 1;
			named.Name = "n" + seed;
			named.Values = array;
			named.Count = 2;
			array[0] = seed;
			slot = seed * 2;
			span[2] = seed * 3;
			color |= Color.Blue;
			maybe = seed + 1;
			ThrowIf(true, "k");
		}
		catch (InvalidOperationException)
		{
			slot += 1;
			span[3] = 9;
			return pair + " " + named.Name + " " + named.Values!.Length + " " + named.Count + " " + array[0] + array[1] + array[2] + array[3]
				+ " " + color + " " + maybe + " " + span.Length;
		}
		return "no";
	}

	// ---- temporaries of the C# compiler ----

	private static string Temporaries(int seed)
	{
		var log = new List<string>();
		object gate = new object();
		var items = new List<int> { seed, seed + 1, seed + 2 };
		int total = 0;
		try
		{
			lock (gate)
			{
				using (var resource = new Resource(log, "r" + seed))
				{
					foreach (int item in items)
					{
						total += item;
						ThrowIf(item == seed + 1, "t" + item);
					}
				}
			}
		}
		catch (InvalidOperationException e)
		{
			log.Add(e.Message + " " + total);
		}

		// the lock was released by the finally block of the lock statement
		bool free = System.Threading.Monitor.TryEnter(gate);
		if (free) System.Threading.Monitor.Exit(gate);
		return string.Join(",", log) + " " + free;
	}

	private static string Expressions(int[] data, int seed)
	{
		int index = 0;
		string text = "";
		try
		{
			data[index++] += Id(seed);
			text += data[0] + ",";
			data[index++] += Id(seed) * 2;
			text += (seed > 2 ? data[1] : -data[1]) + ",";
			data[index++] += data[seed + 100];
			text += "no";
		}
		catch (IndexOutOfRangeException)
		{
			text += index + ":" + data[0] + ":" + data[1] + ":" + data[2];
		}
		return text;
	}

	// ---- many variables at once ----

	private static string Many(int seed)
	{
		int a = seed, b = seed + 1, c = seed + 2, d = seed + 3, e = seed + 4, f = seed + 5, g = seed + 6, h = seed + 7;
		long i = seed + 8, j = seed + 9, k = seed + 10, l = seed + 11;
		double m = seed + 12.5, n = seed + 13.5, o = seed + 14.5, p = seed + 15.5;
		string q = "q" + seed, r = "r" + seed;
		try
		{
			a += 1; c += 1; e += 1; g += 1; i += 1; k += 1; m += 1; o += 1; q += "!";
			ThrowIf(true, "many");
		}
		catch (InvalidOperationException)
		{
			return (a + b + c + d + e + f + g + h) + " " + (i + j + k + l) + " " + (m + n + o + p) + " " + q + r;
		}
		return "no";
	}

	// ---- the value a method returns through a finally block ----

	private static int ReturnThroughFinally(int seed, int[] log)
	{
		int value = seed;
		try
		{
			value += 10;
			return value;
		}
		finally
		{
			value += 100;
			log[0] = value;
		}
	}

	private static void Main()
	{
		Console.WriteLine("before region, catch: " + BeforeRegionCatch(5));
		Console.WriteLine("before region, finally: " + BeforeRegionFinally(3));
		Console.WriteLine("after region: " + AfterRegion(3));
		Console.WriteLine("after region in a loop: " + AfterRegionInLoop(7));
		Console.WriteLine("inside region: " + InsideRegion(2));

		Console.WriteLine("through ref locals: " + ThroughRefLocals(3));
		Console.WriteLine("through calls: " + ThroughCalls(3));
		Console.WriteLine("through pointers: " + ThroughPointers(3));

		int[] data = { 4, 8, 15 };
		Console.WriteLine("own checks: " + OwnChecks(data, 7, 1, "s"));
		Console.WriteLine("own checks: " + OwnChecks(data, 1, 0, "s"));
		Console.WriteLine("own checks: " + OwnChecks(data, 1, 2, data));
		Console.WriteLine("own checks: " + OwnChecks(data, 1, 2, "s"));
		Console.WriteLine("own checks: " + OwnChecks(data, 1, 100, "s"));
		Console.WriteLine("null check: " + NullCheck(null, null, 1));
		Console.WriteLine("null check: " + NullCheck(data, null, 2));
		Console.WriteLine("null check: " + NullCheck(data, new Named { Name = "abc" }, 3));

		Console.WriteLine("loop: " + Loop(10));
		Console.WriteLine("loop with finally: " + LoopWithFinally(5));
		Console.WriteLine("loop with finally: " + LoopWithFinally(9));
		Console.WriteLine("retry: " + Retry(2));
		Console.WriteLine("retry: " + Retry(9));

		Console.WriteLine("filter: " + Filter(3, 20));
		Console.WriteLine("filter: " + Filter(3, 40));
		Console.WriteLine("filter: " + Filter(0, 5));
		Console.WriteLine("filter writes: " + FilterWrites(10));

		Console.WriteLine("nested: " + Nested(1));
		Console.WriteLine("two regions: " + TwoRegions(1));
		Console.WriteLine("two regions: " + TwoRegions(2));
		Console.WriteLine("two regions: " + TwoRegions(3));
		Console.WriteLine("from deep: " + FromDeep(6, 3));
		Console.WriteLine("from deep: " + FromDeep(6, 9));

		int byRef = 50;
		Console.WriteLine("parameters: " + Parameters(1, 2, 3, "p", new Pair(4, 5), ref byRef, out long result) + " " + byRef + " " + result);
		var counter = new Counter();
		Console.WriteLine("this: " + counter.Add(4) + ", " + counter.Add(9) + ", " + counter.Add(5));
		var meter = new Meter();
		Console.WriteLine("this of a struct: " + meter.Raise(3) + ", " + meter.Raise(4) + ", " + meter.Reading);
		Console.WriteLine("generic: " + Generic(1, 2, true) + ", " + Generic("x", "y", true) + ", " + Generic(1.5, 2.5, false));

		Console.WriteLine("kinds: " + Kinds(3));
		Console.WriteLine("temporaries: " + Temporaries(7));
		Console.WriteLine("expressions: " + Expressions(new int[3], 3));
		Console.WriteLine("many: " + Many(1));

		int[] log = new int[1];
		Console.WriteLine("return through finally: " + ReturnThroughFinally(1, log) + " " + log[0]);
	}
}
