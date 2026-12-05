using System;
using IL2X;

// Extern methods mapped directly to C functions with [NativeExtern]. This test only runs on C targets.
internal static unsafe class Native
{
	[NativeExtern(NativeTarget.C, "abs", Header = "<stdlib.h>")]
	public static extern int Abs(int value);

	[NativeExtern(NativeTarget.C, "strlen", Header = "<string.h>")]
	public static extern nuint StringLength(byte* text);

	[NativeExtern(NativeTarget.C, "memset", Header = "<string.h>")]
	public static extern void* Fill(void* destination, int value, nuint count);

	[NativeExtern(NativeTarget.C, "memcmp", Header = "<string.h>")]
	public static extern int Compare(void* left, void* right, nuint count);

	[NativeExtern(NativeTarget.C, "strtol", Header = "<stdlib.h>")]
	public static extern int Parse(byte* text, byte** end, int radix);

	[NativeExtern(NativeTarget.C, "sqrt", Header = "<math.h>")]
	public static extern double SquareRoot(double value);

	[NativeExtern(NativeTarget.C, "toupper", Header = "<ctype.h>")]
	public static extern int ToUpper(int character);
}

internal static unsafe class Program
{
	private static int Main()
	{
		Console.WriteLine(Native.Abs(-42));
		Console.WriteLine((int)(Native.SquareRoot(144.0) * 10));
		Console.WriteLine((char)Native.ToUpper('q'));

		byte[] text = new byte[16];
		fixed (byte* buffer = text)
		{
			Native.Fill(buffer, '7', 3);
			Console.WriteLine((int)Native.StringLength(buffer));

			byte* end;
			int parsed = Native.Parse(buffer, &end, 10);
			Console.WriteLine(parsed);
			Console.WriteLine((int)(end - buffer));

			byte seven = (byte)'7';
			Console.WriteLine(Native.Compare(buffer, &seven, 1) == 0);
			Console.WriteLine(Native.Compare(buffer + 3, &seven, 1) < 0);
			return parsed % 256;
		}
	}
}
