using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

// [LibraryImport]: P/Invoke methods whose marshalling the C# compiler writes as code (the LibraryImport source
// generator of the .NET SDK). What IL2X compiles is that code, which calls the marshaller types of
// System.Runtime.InteropServices.Marshalling, and an inner [DllImport] method whose arguments need no conversion.
//
// The native functions are those of the C runtime of Windows (msvcrt.dll) and two of kernel32.dll.
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal unsafe delegate int CompareInts(int* left, int* right);

internal enum Radix
{
	Decimal = 10,
	Hexadecimal = 16
}

[StructLayout(LayoutKind.Sequential)]
internal struct Point
{
	public int X;
	public int Y;
}

internal struct Fraction
{
	public int Numerator;
	public int Denominator;
}

// a marshaller without state, named where it is used ([MarshalUsing]): a Fraction as one 64-bit number
[CustomMarshaller(typeof(Fraction), MarshalMode.Default, typeof(FractionMarshaller))]
internal static class FractionMarshaller
{
	public static long ConvertToUnmanaged(Fraction managed) => ((long)managed.Denominator << 32) | (uint)managed.Numerator;
	public static Fraction ConvertToManaged(long unmanaged) => new Fraction { Numerator = (int)unmanaged, Denominator = (int)(unmanaged >> 32) };
}

// a type that names its marshaller itself
[NativeMarshalling(typeof(CelsiusMarshaller))]
internal struct Celsius
{
	public double Degrees;
}

[CustomMarshaller(typeof(Celsius), MarshalMode.Default, typeof(CelsiusMarshaller))]
internal static class CelsiusMarshaller
{
	public static int ConvertToUnmanaged(Celsius managed) => (int)managed.Degrees;
	public static Celsius ConvertToManaged(int unmanaged) => new Celsius { Degrees = unmanaged };
}

internal sealed class Digits
{
	public string Text = "";
}

// a marshaller with state: it allocates the native form and releases it after the call
[CustomMarshaller(typeof(Digits), MarshalMode.ManagedToUnmanagedIn, typeof(In))]
internal static unsafe class DigitsMarshaller
{
	internal static int Allocated;
	internal static int Freed;

	internal struct In
	{
		private byte* _text;

		public void FromManaged(Digits managed)
		{
			_text = (byte*)NativeMemory.Alloc((nuint)managed.Text.Length + 1);
			for (int i = 0; i < managed.Text.Length; ++i) _text[i] = (byte)managed.Text[i];
			_text[managed.Text.Length] = 0;
			++Allocated;
		}

		public byte* ToUnmanaged() => _text;

		public void Free()
		{
			NativeMemory.Free(_text);
			++Freed;
		}
	}
}

// text native code owns: read, never released
[CustomMarshaller(typeof(string), MarshalMode.ManagedToUnmanagedOut, typeof(StaticTextMarshaller))]
internal static unsafe class StaticTextMarshaller
{
	public static string? ConvertToManaged(byte* unmanaged) => Marshal.PtrToStringUTF8((IntPtr)unmanaged);
}

// the marshaller of the elements of a span of bool: one byte each
[CustomMarshaller(typeof(bool), MarshalMode.Default, typeof(ByteBoolMarshaller))]
internal static class ByteBoolMarshaller
{
	public static byte ConvertToUnmanaged(bool managed) => (byte)(managed ? 1 : 0);
	public static bool ConvertToManaged(byte unmanaged) => unmanaged != 0;
}

// memory of the C runtime, released when the handle is
internal sealed class MemoryHandle : SafeHandle
{
	internal static int Released;

	public MemoryHandle() : base(IntPtr.Zero, true)
	{
	}

	public override bool IsInvalid => handle == IntPtr.Zero;

	protected override bool ReleaseHandle()
	{
		Crt.free(handle);
		++Released;
		return true;
	}
}

internal static unsafe partial class Crt
{
	private const string Library = "msvcrt";

	// ---- arguments that need no conversion ----

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int abs(int value);

	[LibraryImport(Library, EntryPoint = "strlen")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nuint LengthOfBytes(byte* text);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial double frexp(double value, out int exponent);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nint memcpy(out Point destination, in Point source, nuint count);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nint memset(ref Point destination, int value, nuint count);

	[LibraryImport(Library, EntryPoint = "_itoa")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial byte* Format(int value, byte* buffer, Radix radix);

	// ---- bool and char ----

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static partial bool isdigit(int character);

	[LibraryImport(Library, EntryPoint = "abs")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int AbsOfBool([MarshalAs(UnmanagedType.Bool)] bool value);

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf16)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial char towupper(char character);

	// ---- strings ----

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf16)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nuint wcslen(string text);

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf16)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int wcscmp(string left, string right);

	[LibraryImport(Library, EntryPoint = "wcslen")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nuint LengthOfWide([MarshalAs(UnmanagedType.LPWStr)] string text);

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nuint strlen(string text);

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int strcmp(string left, string right);

	[LibraryImport(Library, EntryPoint = "strlen")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nuint LengthOfUtf8([MarshalAs(UnmanagedType.LPUTF8Str)] string text);

	[LibraryImport(Library, EntryPoint = "atoi")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int ParseAnsi([MarshalAs(UnmanagedType.LPStr)] string text);

	// free(NULL) does nothing: a null string is passed as a null pointer
	[LibraryImport(Library, EntryPoint = "free", StringMarshalling = StringMarshalling.Utf8)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial void FreeNothing(string? text);

	[LibraryImport(Library, EntryPoint = "strchr", StringMarshalling = StringMarshalling.Utf8)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	[return: MarshalUsing(typeof(StaticTextMarshaller))]
	internal static partial string? Find(byte* text, int character);

	// ---- arrays and spans ----

	// elements that are the same in native code: the array is pinned and passed as it is
	[LibraryImport(Library, EntryPoint = "memcpy")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nint CopyInts(int[]? destination, int[]? source, nuint count);

	[LibraryImport(Library, EntryPoint = "memcpy")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nint CopyPoints(Span<Point> destination, ReadOnlySpan<Point> source, nuint count);

	// elements that are converted one by one: a bool as one byte
	[LibraryImport(Library, EntryPoint = "memcpy")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nint CopyFromBools(byte* destination, [MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U1)] bool[] source, nuint count);

	[LibraryImport(Library, EntryPoint = "memcpy")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nint CopyToBools([In, Out, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U1)] bool[] destination, byte* source, nuint count);

	[LibraryImport(Library, EntryPoint = "memcpy")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nint CopyFromBoolSpan(byte* destination, [MarshalUsing(typeof(ByteBoolMarshaller), ElementIndirectionDepth = 1)] ReadOnlySpan<bool> source, nuint count);

	[LibraryImport(Library, EntryPoint = "memcpy", StringMarshalling = StringMarshalling.Utf16)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nint CopyFromChars(ushort* destination, Span<char> source, nuint count);

	[LibraryImport(Library, EntryPoint = "memcpy")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nint CopyPointers(nint* destination, int*[] source, nuint count);

	// ---- handles ----

	[LibraryImport(Library, EntryPoint = "malloc")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial MemoryHandle Allocate(nuint size);

	[LibraryImport(Library, EntryPoint = "memset")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial nint Fill(MemoryHandle destination, int value, nuint count);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial void free(nint memory);

	// ---- marshallers of the program ----

	[LibraryImport(Library, EntryPoint = "_abs64")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	[return: MarshalUsing(typeof(FractionMarshaller))]
	internal static partial Fraction Positive([MarshalUsing(typeof(FractionMarshaller))] Fraction value);

	[LibraryImport(Library, EntryPoint = "abs")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial Celsius Warm(Celsius value);

	[LibraryImport(Library, EntryPoint = "atoi")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int Parse([MarshalUsing(typeof(DigitsMarshaller))] Digits text);

	// ---- native code calls back ----

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial void qsort(int* values, nuint count, nuint size, delegate* unmanaged[Cdecl]<int*, int*, int> compare);

	[LibraryImport(Library, EntryPoint = "qsort")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial void SortWithDelegate(int* values, nuint count, nuint size, CompareInts compare);

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static int Descending(int* left, int* right) => *right - *left;
}

internal static unsafe partial class Kernel
{
	[LibraryImport("kernel32", SetLastError = true)]
	internal static partial void SetLastError(uint code);

	[LibraryImport("kernel32", EntryPoint = "SetLastError")]
	internal static partial void SetLastErrorUnobserved(uint code);

	[LibraryImport("kernel32", EntryPoint = "GetFileAttributesW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
	internal static partial uint GetFileAttributes(string path);
}

internal static unsafe partial class Missing
{
	[LibraryImport("il2x_no_such_library")]
	internal static partial int Function();

	[LibraryImport("msvcrt", EntryPoint = "il2x_no_such_function")]
	internal static partial int NoSuchFunction();
}

internal static unsafe class Program
{
	private static int s_comparisons;

	private static int Ascending(int* left, int* right)
	{
		++s_comparisons;
		return *left - *right;
	}

	private static string Join(int* values, int count)
	{
		string text = "";
		for (int i = 0; i < count; ++i) text += (i == 0 ? "" : " ") + values[i];
		return text;
	}

	private static void Blittable()
	{
		byte* text = stackalloc byte[4];
		text[0] = (byte)'a'; text[1] = (byte)'b'; text[2] = (byte)'c'; text[3] = 0;
		Console.WriteLine("abs: " + Crt.abs(-42) + " " + Crt.LengthOfBytes(text));

		double mantissa = Crt.frexp(48.0, out int exponent);
		Console.WriteLine("out: " + mantissa + " " + exponent);

		var source = new Point { X = 11, Y = -3 };
		Crt.memcpy(out Point copy, in source, (nuint)sizeof(Point));
		Console.WriteLine("in, out: " + copy.X + " " + copy.Y);
		Crt.memset(ref copy, 1, (nuint)sizeof(Point));
		Console.WriteLine("ref: " + copy.X + " " + copy.Y);

		byte* buffer = stackalloc byte[16];
		Crt.Format(255, buffer, Radix.Hexadecimal);
		string hexadecimal = Marshal.PtrToStringUTF8((IntPtr)buffer)!;
		Crt.Format(255, buffer, Radix.Decimal);
		Console.WriteLine("enum: " + hexadecimal + " " + Marshal.PtrToStringUTF8((IntPtr)buffer));
	}

	private static void BoolAndChar()
	{
		Console.WriteLine("bool result: " + Crt.isdigit('7') + " " + Crt.isdigit('x'));
		Console.WriteLine("bool argument: " + Crt.AbsOfBool(true) + " " + Crt.AbsOfBool(false));
		Console.WriteLine("char: " + Crt.towupper('q') + " " + (int)Crt.towupper('\u00E9'));
	}

	private static void Strings()
	{
		Console.WriteLine("utf16: " + Crt.wcslen("direct") + " " + Crt.wcslen("") + " " + Crt.wcslen("h\u00E9llo \u4E16\u754C") + " " + Crt.LengthOfWide("wide"));
		Console.WriteLine("utf16 compare: " + (Crt.wcscmp("alpha", "beta") < 0) + " " + (Crt.wcscmp("same", "same") == 0));

		// 300 characters do not fit the 256 bytes the generated code has on the stack
		string longText = new string('x', 300);
		Console.WriteLine("utf8: " + Crt.strlen("direct") + " " + Crt.strlen("") + " " + Crt.strlen("h\u00E9llo \u4E16\u754C") + " " + Crt.strlen(longText) + " " + Crt.LengthOfUtf8("\u00E9\u00E9"));
		Console.WriteLine("utf8 compare: " + (Crt.strcmp("alpha", "beta") < 0) + " " + (Crt.strcmp(longText, longText) == 0));
		Console.WriteLine("ansi: " + Crt.ParseAnsi("1234"));

		Crt.FreeNothing(null);
		Console.WriteLine("null string: passed");

		byte* text = Utf8StringMarshaller.ConvertToUnmanaged("key=value");
		Console.WriteLine("string result: " + Crt.Find(text, '=') + " " + (Crt.Find(text, '#') == null));
		Console.WriteLine("utf8 marshaller: " + Crt.LengthOfBytes(text) + " " + Utf8StringMarshaller.ConvertToManaged(text) + " " + (Utf8StringMarshaller.ConvertToUnmanaged(null) == null) + " " + (Utf8StringMarshaller.ConvertToManaged(null) == null));
		Utf8StringMarshaller.Free(text);

		ushort* wide = Utf16StringMarshaller.ConvertToUnmanaged("w\u00EFde");
		Console.WriteLine("utf16 marshaller: " + wide[1] + " " + wide[4] + " " + Utf16StringMarshaller.ConvertToManaged(wide)!.Length + " " + (Utf16StringMarshaller.ConvertToUnmanaged(null) == null) + " " + (Utf16StringMarshaller.ConvertToManaged(null) == null));
		Utf16StringMarshaller.Free(wide);

		byte* ansi = AnsiStringMarshaller.ConvertToUnmanaged("ansi");
		Console.WriteLine("ansi marshaller: " + Crt.LengthOfBytes(ansi) + " " + AnsiStringMarshaller.ConvertToManaged(ansi));
		AnsiStringMarshaller.Free(ansi);
	}

	private static void Collections()
	{
		int[] source = new int[4];
		for (int i = 0; i < source.Length; ++i) source[i] = (i + 1) * 11;
		int[] destination = new int[4];
		Crt.CopyInts(destination, source, (nuint)(source.Length * sizeof(int)));
		Crt.CopyInts(null, null, 0);
		Console.WriteLine("int array: " + destination[0] + " " + destination[3]);

		Span<Point> points = stackalloc Point[2];
		Point[] corners = new Point[2];
		corners[1].X = 5;
		corners[1].Y = -6;
		Crt.CopyPoints(points, corners, (nuint)(2 * sizeof(Point)));
		Crt.CopyPoints(default, default, 0);
		Console.WriteLine("span: " + points[0].X + " " + points[1].X + " " + points[1].Y);

		bool[] flags = new bool[3];
		flags[0] = true;
		flags[2] = true;
		byte* bytes = stackalloc byte[4];
		bytes[3] = 77;
		Crt.CopyFromBools(bytes, flags, 3);
		Console.WriteLine("bool array: " + bytes[0] + " " + bytes[1] + " " + bytes[2] + " " + bytes[3]);

		bytes[0] = 0; bytes[1] = 1; bytes[2] = 0;
		Crt.CopyToBools(flags, bytes, 3);
		Console.WriteLine("bool array back: " + flags[0] + " " + flags[1] + " " + flags[2]);

		// 600 elements do not fit the 512 bytes the generated code has on the stack
		bool[] many = new bool[600];
		many[599] = true;
		byte* manyBytes = stackalloc byte[600];
		Crt.CopyFromBools(manyBytes, many, 600);
		Console.WriteLine("long bool array: " + manyBytes[0] + " " + manyBytes[599]);

		Crt.CopyFromBoolSpan(bytes, flags, 3);
		Console.WriteLine("bool span: " + bytes[0] + " " + bytes[1] + " " + bytes[2]);

		ushort* units = stackalloc ushort[3];
		Span<char> letters = new char[3];
		letters[0] = 'a'; letters[1] = '\u00E9'; letters[2] = '\u4E16';
		Crt.CopyFromChars(units, letters, 3 * sizeof(ushort));
		Console.WriteLine("char span: " + units[0] + " " + units[1] + " " + units[2]);

		int first = 4, second = 9;
		int*[] pointers = new int*[2];
		pointers[0] = &first;
		pointers[1] = &second;
		nint* copied = stackalloc nint[2];
		Crt.CopyPointers(copied, pointers, (nuint)(2 * sizeof(nint)));
		Console.WriteLine("pointer array: " + *(int*)copied[0] + " " + *(int*)copied[1]);
	}

	private static void Handles()
	{
		MemoryHandle memory = Crt.Allocate(8);
		Console.WriteLine("handle result: " + memory.IsInvalid + " " + memory.IsClosed);
		Crt.Fill(memory, 0x41, 8);
		byte* bytes = (byte*)memory.DangerousGetHandle();
		Console.WriteLine("handle argument: " + bytes[0] + " " + bytes[7]);
		memory.Dispose();
		Console.WriteLine("handle released: " + memory.IsClosed + " " + MemoryHandle.Released);

		try
		{
			Crt.Fill(memory, 0, 8);
			Console.WriteLine("closed handle: no exception");
		}
		catch (ObjectDisposedException)
		{
			Console.WriteLine("closed handle: ObjectDisposedException");
		}
	}

	private static void CustomMarshallers()
	{
		Fraction fraction = Crt.Positive(new Fraction { Numerator = 7, Denominator = -1 });
		Console.WriteLine("stateless marshaller: " + fraction.Numerator + " " + fraction.Denominator);

		Celsius warm = Crt.Warm(new Celsius { Degrees = -21.5 });
		Console.WriteLine("marshaller of the type: " + warm.Degrees);

		int parsed = Crt.Parse(new Digits { Text = "4711" });
		Console.WriteLine("marshaller with state: " + parsed + " " + DigitsMarshaller.Allocated + " " + DigitsMarshaller.Freed);
	}

	private static void Callbacks()
	{
		int* values = stackalloc int[5];
		values[0] = 3; values[1] = 9; values[2] = 1; values[3] = 7; values[4] = 5;
		Crt.qsort(values, 5, sizeof(int), &Crt.Descending);
		Console.WriteLine("function pointer: " + Join(values, 5));

		Crt.SortWithDelegate(values, 5, sizeof(int), Ascending);
		Console.WriteLine("delegate: " + Join(values, 5) + " " + (s_comparisons > 0));
	}

	private static void Errors()
	{
		// read before anything is printed: the console of .NET calls functions that store their error as well
		Kernel.SetLastError(1234);
		int stored = Marshal.GetLastPInvokeError();
		Kernel.SetLastErrorUnobserved(99);
		int afterUnobserved = Marshal.GetLastPInvokeError();
		Console.WriteLine("last error: " + stored);
		Console.WriteLine("not asked for: " + afterUnobserved);

		uint attributes = Kernel.GetFileAttributes("Q:\\il2x\\no such file?");
		Console.WriteLine("failed call: " + (attributes == 0xFFFFFFFF) + " " + (Marshal.GetLastPInvokeError() != 0) + " " + (Marshal.GetLastPInvokeError() != 1234));

		try
		{
			Missing.Function();
			Console.WriteLine("missing library: no exception");
		}
		catch (DllNotFoundException)
		{
			Console.WriteLine("missing library: DllNotFoundException");
		}

		try
		{
			Missing.NoSuchFunction();
			Console.WriteLine("missing function: no exception");
		}
		catch (EntryPointNotFoundException)
		{
			Console.WriteLine("missing function: EntryPointNotFoundException");
		}
	}

	private static int Main()
	{
		Blittable();
		BoolAndChar();
		Strings();
		Collections();
		Handles();
		CustomMarshallers();
		Callbacks();
		Errors();
		return 12;
	}
}
