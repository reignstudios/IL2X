using System;
using System.Runtime.InteropServices;
using System.Threading;

// Interlocked.Exchange and Interlocked.CompareExchange on variables of 1 and 2 bytes: the overloads of .NET 9
// for byte, sbyte, short and ushort, and the generic forms for bool, char and enums of these sizes.
//
// A variable of this size has neighbours in the same 4 bytes of memory. The test checks that they keep their
// values, also while other threads change them.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal enum Small : byte
{
	None,
	One,
	Last = 200,
}

internal enum Medium : short
{
	Low = -300,
	Zero = 0,
	High = 300,
}

internal sealed class Fields
{
	public byte Before = 0x11;
	public bool Flag;
	public byte After = 0x22;
	public sbyte Signed = -5;
	public short BeforeShort = 0x3333;
	public char Letter = 'a';
	public ushort AfterShort = 0x4444;
	public Small Small;
	public byte Between = 0x55;
	public Medium Medium;

	public override string ToString() =>
		Before.ToString("X") + " " + Flag + " " + After.ToString("X") + " " + Signed + " " + BeforeShort.ToString("X") + " " + (int)Letter + " " + AfterShort.ToString("X")
		+ " " + Small + " " + Between.ToString("X") + " " + Medium;
}

[StructLayout(LayoutKind.Sequential)]
internal struct Eight
{
	public byte B0, B1, B2, B3, B4, B5, B6, B7;

	public override string ToString() => B0 + " " + B1 + " " + B2 + " " + B3 + " " + B4 + " " + B5 + " " + B6 + " " + B7;
}

internal static class Program
{
	private const int Threads = 4;
	private const int Rounds = 2000;

	private static byte staticByte = 7;
	private static bool staticFlag;
	private static short staticShort = -2;
	private static bool locked;
	private static int guarded;

	private static void Main()
	{
		Overloads();
		Generic();
		Neighbours();
		Statics();
		Refused();
		ManyThreads();
	}

	private static void Overloads()
	{
		Console.WriteLine("-- the overloads");
		byte b = 1;
		Console.WriteLine("byte: " + Interlocked.Exchange(ref b, (byte)255) + " -> " + b
			+ ", equal: " + Interlocked.CompareExchange(ref b, (byte)0, (byte)255) + " -> " + b
			+ ", different: " + Interlocked.CompareExchange(ref b, (byte)9, (byte)255) + " -> " + b);

		sbyte s = -128;
		Console.WriteLine("sbyte: " + Interlocked.Exchange(ref s, (sbyte)127) + " -> " + s
			+ ", equal: " + Interlocked.CompareExchange(ref s, (sbyte)-1, (sbyte)127) + " -> " + s
			+ ", different: " + Interlocked.CompareExchange(ref s, (sbyte)9, (sbyte)127) + " -> " + s);

		short h = -32768;
		Console.WriteLine("short: " + Interlocked.Exchange(ref h, (short)32767) + " -> " + h
			+ ", equal: " + Interlocked.CompareExchange(ref h, (short)-2, (short)32767) + " -> " + h
			+ ", different: " + Interlocked.CompareExchange(ref h, (short)9, (short)32767) + " -> " + h);

		ushort u = 65535;
		Console.WriteLine("ushort: " + Interlocked.Exchange(ref u, (ushort)1) + " -> " + u
			+ ", equal: " + Interlocked.CompareExchange(ref u, (ushort)40000, (ushort)1) + " -> " + u
			+ ", different: " + Interlocked.CompareExchange(ref u, (ushort)9, (ushort)1) + " -> " + u);
	}

	private static void Generic()
	{
		Console.WriteLine("-- the generic forms");
		var fields = new Fields();
		Console.WriteLine(fields.ToString());

		Console.WriteLine("bool: " + Interlocked.Exchange(ref fields.Flag, true) + ", " + Interlocked.Exchange(ref fields.Flag, true)
			+ ", " + Interlocked.CompareExchange(ref fields.Flag, false, true) + ", " + Interlocked.CompareExchange(ref fields.Flag, true, true) + " -> " + fields.Flag);
		Console.WriteLine("char: " + Interlocked.Exchange(ref fields.Letter, 'b') + ", " + Interlocked.CompareExchange(ref fields.Letter, '\u20AC', 'b')
			+ ", " + (int)Interlocked.CompareExchange(ref fields.Letter, 'x', 'b') + " -> " + (int)fields.Letter);
		Console.WriteLine("an enum of 1 byte: " + Interlocked.Exchange(ref fields.Small, Small.Last) + ", " + Interlocked.CompareExchange(ref fields.Small, Small.One, Small.Last)
			+ ", " + Interlocked.CompareExchange(ref fields.Small, Small.None, Small.Last) + " -> " + fields.Small);
		Console.WriteLine("an enum of 2 bytes: " + Interlocked.Exchange(ref fields.Medium, Medium.Low) + ", " + Interlocked.CompareExchange(ref fields.Medium, Medium.High, Medium.Low)
			+ ", " + Interlocked.CompareExchange(ref fields.Medium, Medium.Zero, Medium.Low) + " -> " + fields.Medium);
		Console.WriteLine("sbyte: " + Interlocked.Exchange<sbyte>(ref fields.Signed, -128) + ", " + Interlocked.CompareExchange<sbyte>(ref fields.Signed, 127, -128) + " -> " + fields.Signed);
		Console.WriteLine("int: " + Interlocked.Exchange<int>(ref guarded, 5) + ", long: " + Exchanged(1L << 40) + ", uint: " + Exchanged(4000000000u));
		guarded = 0;

		// the fields beside them are as they were
		Console.WriteLine(fields.ToString());
	}

	private static T Exchanged<T>(T value) where T : struct
	{
		T variable = default;
		Interlocked.Exchange(ref variable, value);
		return Interlocked.CompareExchange(ref variable, default, value);
	}

	private static void Neighbours()
	{
		Console.WriteLine("-- the bytes beside the variable");

		// every place in 8 bytes that lie side by side
		var eight = new Eight { B0 = 10, B1 = 11, B2 = 12, B3 = 13, B4 = 14, B5 = 15, B6 = 16, B7 = 17 };
		int old = Interlocked.Exchange(ref eight.B0, (byte)100) + Interlocked.Exchange(ref eight.B1, (byte)101) + Interlocked.Exchange(ref eight.B2, (byte)102)
			+ Interlocked.Exchange(ref eight.B3, (byte)103) + Interlocked.Exchange(ref eight.B4, (byte)104) + Interlocked.Exchange(ref eight.B5, (byte)105)
			+ Interlocked.Exchange(ref eight.B6, (byte)106) + Interlocked.Exchange(ref eight.B7, (byte)107);
		Console.WriteLine("a structure: " + eight + ", before: " + old);

		var bytes = new byte[19];
		for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)i;
		int wrong = 0;
		for (int i = 0; i < bytes.Length; i++)
		{
			if (Interlocked.CompareExchange(ref bytes[i], (byte)(200 + i), (byte)i) != i) wrong++;
			for (int other = 0; other < bytes.Length; other++)
			{
				if (bytes[other] != (other <= i ? 200 + other : other)) wrong++;
			}
		}
		Console.WriteLine("an array of bytes: " + wrong + " wrong, the last: " + bytes[bytes.Length - 1]);

		var shorts = new short[9];
		for (int i = 0; i < shorts.Length; i++) shorts[i] = (short)(-i);
		wrong = 0;
		for (int i = 0; i < shorts.Length; i++)
		{
			if (Interlocked.Exchange(ref shorts[i], (short)(1000 + i)) != -i) wrong++;
			for (int other = 0; other < shorts.Length; other++)
			{
				if (shorts[other] != (other <= i ? 1000 + other : -other)) wrong++;
			}
		}
		Console.WriteLine("an array of shorts: " + wrong + " wrong, the last: " + shorts[shorts.Length - 1]);

		var flags = new bool[5];
		bool before = Interlocked.Exchange(ref flags[1], true) | Interlocked.Exchange(ref flags[3], true);
		Console.WriteLine("an array of bools: " + before + ", " + flags[0] + " " + flags[1] + " " + flags[2] + " " + flags[3] + " " + flags[4]);
	}

	private static void Statics()
	{
		Console.WriteLine("-- static variables");
		Console.WriteLine("byte: " + Interlocked.Exchange(ref staticByte, (byte)8) + " -> " + staticByte
			+ ", bool: " + Interlocked.CompareExchange(ref staticFlag, true, false) + " -> " + staticFlag
			+ ", short: " + Interlocked.CompareExchange(ref staticShort, (short)3, (short)-2) + " -> " + staticShort);
	}

	private static void Refused()
	{
		Console.WriteLine("-- what is not exchanged");
		try
		{
			Guid id = default;
			Interlocked.Exchange(ref id, Guid.Empty);
			Console.WriteLine("a Guid: no exception");
		}
		catch (Exception exception)
		{
			Console.WriteLine("a Guid: " + exception.GetType().Name);
		}
	}

	private static void ManyThreads()
	{
		Console.WriteLine("-- several threads");

		// each thread counts in a byte of its own; the bytes lie side by side
		var cells = new byte[Threads];
		var words = new ushort[Threads];
		ushort common = 0;
		Run(index =>
		{
			for (int round = 0; round < Rounds; round++)
			{
				byte seen;
				do
				{
					seen = cells[index];
				}
				while (Interlocked.CompareExchange(ref cells[index], (byte)(seen + 1), seen) != seen);

				ushort old = Interlocked.Exchange(ref words[index], (ushort)(round + 1));
				if (old != round) Interlocked.Exchange(ref words[index], ushort.MaxValue);

				// and all of them in one variable of 2 bytes
				ushort total;
				do
				{
					total = Volatile.Read(ref common);
				}
				while (Interlocked.CompareExchange(ref common, (ushort)(total + 1), total) != total);
			}
		});
		Console.WriteLine("bytes side by side: " + cells[0] + " " + cells[1] + " " + cells[2] + " " + cells[3]);
		Console.WriteLine("shorts side by side: " + words[0] + " " + words[1] + " " + words[2] + " " + words[3]);
		Console.WriteLine("one variable for all: " + common);

		// a bool as a lock
		Run(index =>
		{
			for (int round = 0; round < Rounds; round++)
			{
				while (Interlocked.Exchange(ref locked, true)) Thread.Yield();
				guarded++;
				Volatile.Write(ref locked, false);
			}
		});
		Console.WriteLine("under a lock of one bool: " + guarded);
	}

	private static void Run(Action<int> work)
	{
		var threads = new Thread[Threads];
		for (int i = 0; i < Threads; i++)
		{
			int index = i;
			threads[i] = new Thread(() => work(index));
			threads[i].Start();
		}
		foreach (var thread in threads) thread.Join();
	}
}
