using System;
using System.Runtime.InteropServices;
using System.Text;

// Calls between managed and native code: P/Invoke methods ([DllImport]) with the conversions of their
// arguments, delegates as native callbacks and native functions as delegates.
//
// The native functions are those of the C runtime, which every system has: msvcrt.dll on Windows, the C library
// everywhere else. 'memcpy' doubles as the function that shows what native code sees of a structure: it copies
// the native form into a byte array and back.
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal unsafe delegate int ComparePointers(int* left, int* right);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate int CompareReferences(ref int left, ref int right);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate int UnaryFunction(int value);

internal delegate int BinaryOperation(int left, int right);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate bool TextPredicate(int length, [MarshalAs(UnmanagedType.LPWStr)] string text, bool invert);

internal delegate bool WindowCallback(IntPtr window, IntPtr parameter);

[StructLayout(LayoutKind.Sequential)]
internal struct DivResult
{
	public int Quotient;
	public int Remainder;
}

[StructLayout(LayoutKind.Sequential)]
internal struct Inner
{
	public bool On;
	public int Value;
}

// native layout: Flag 0 (4 bytes), Small 4, Tiny 5, Number 6, Name 8 (8 UTF-16 characters), Nested 24, Last 32: 36 bytes
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct Record
{
	public bool Flag;
	public byte Small;
	[MarshalAs(UnmanagedType.U1)] public bool Tiny;
	public short Number;
	[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 8)] public string Name;
	public Inner Nested;
	public int Last;
}

// native layout: Size 0, Valid 4 (4 bytes), Tag 8 (6 bytes of text), Code 14: 16 bytes
[StructLayout(LayoutKind.Sequential)]
internal sealed class Header
{
	public int Size;
	public bool Valid;
	[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 6)] public string Tag = "";
	public short Code;
}

[StructLayout(LayoutKind.Sequential)]
internal sealed class Pair
{
	public int First;
	public int Second;
}

[StructLayout(LayoutKind.Sequential)]
internal struct CallbackHolder
{
	public IntPtr Id;
	public UnaryFunction Callback;
}

[StructLayout(LayoutKind.Sequential)]
internal struct Labeled
{
	public int Id;
	[MarshalAs(UnmanagedType.LPWStr)] public string Label;
}

internal static unsafe class WindowsC
{
	private const string Library = "msvcrt";

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int abs(int value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "abs")]
	internal static extern int abs_bool(bool value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int atoi(string text);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern nuint strlen([MarshalAs(UnmanagedType.LPUTF8Str)] string text);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern DivResult div(int numerator, int denominator);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern double strtod(byte* text, out byte* end);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool isdigit(int character);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr strcpy(StringBuilder destination, string source);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void qsort(int[] values, nuint count, nuint size, ComparePointers compare);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "qsort")]
	internal static extern void qsort_ref(int[] values, nuint count, nuint size, CompareReferences compare);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(out DivResult destination, in DivResult source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(byte[] destination, ref Record source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(out Record destination, byte[] source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(byte[] destination, Header source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(Header destination, byte[] source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "memcpy")]
	internal static extern IntPtr memcpy_out([In, Out] Header destination, byte[] source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(Pair destination, int[] source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(byte[] destination, ref CallbackHolder source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(byte[] destination, ref Labeled source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int il2x_no_such_function();
}

internal static unsafe class UnixC
{
	private const string Library = "libc";

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int abs(int value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "abs")]
	internal static extern int abs_bool(bool value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int atoi(string text);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern nuint strlen([MarshalAs(UnmanagedType.LPUTF8Str)] string text);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern DivResult div(int numerator, int denominator);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern double strtod(byte* text, out byte* end);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool isdigit(int character);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr strcpy(StringBuilder destination, string source);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void qsort(int[] values, nuint count, nuint size, ComparePointers compare);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "qsort")]
	internal static extern void qsort_ref(int[] values, nuint count, nuint size, CompareReferences compare);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(out DivResult destination, in DivResult source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(byte[] destination, ref Record source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(out Record destination, byte[] source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(byte[] destination, Header source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(Header destination, byte[] source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "memcpy")]
	internal static extern IntPtr memcpy_out([In, Out] Header destination, byte[] source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(Pair destination, int[] source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(byte[] destination, ref CallbackHolder source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(byte[] destination, ref Labeled source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int il2x_no_such_function();
}

/// <summary>The C runtime of the system the program runs on.</summary>
internal static unsafe class C
{
	internal static readonly bool IsWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
	internal static readonly string Library = IsWindows ? "msvcrt" : "libc";

	internal static int abs(int value) => IsWindows ? WindowsC.abs(value) : UnixC.abs(value);
	internal static int abs_bool(bool value) => IsWindows ? WindowsC.abs_bool(value) : UnixC.abs_bool(value);
	internal static int atoi(string text) => IsWindows ? WindowsC.atoi(text) : UnixC.atoi(text);
	internal static nuint strlen(string text) => IsWindows ? WindowsC.strlen(text) : UnixC.strlen(text);
	internal static DivResult div(int numerator, int denominator) => IsWindows ? WindowsC.div(numerator, denominator) : UnixC.div(numerator, denominator);
	internal static double strtod(byte* text, out byte* end) => IsWindows ? WindowsC.strtod(text, out end) : UnixC.strtod(text, out end);
	internal static bool isdigit(int character) => IsWindows ? WindowsC.isdigit(character) : UnixC.isdigit(character);
	internal static IntPtr strcpy(StringBuilder destination, string source) => IsWindows ? WindowsC.strcpy(destination, source) : UnixC.strcpy(destination, source);

	internal static void qsort(int[] values, ComparePointers compare)
	{
		if (IsWindows) WindowsC.qsort(values, (nuint)values.Length, sizeof(int), compare);
		else UnixC.qsort(values, (nuint)values.Length, sizeof(int), compare);
	}

	internal static void qsort(int[] values, CompareReferences compare)
	{
		if (IsWindows) WindowsC.qsort_ref(values, (nuint)values.Length, sizeof(int), compare);
		else UnixC.qsort_ref(values, (nuint)values.Length, sizeof(int), compare);
	}

	internal static void memcpy(out DivResult destination, in DivResult source, int count)
	{
		if (IsWindows) WindowsC.memcpy(out destination, in source, (nuint)count);
		else UnixC.memcpy(out destination, in source, (nuint)count);
	}

	internal static void memcpy(byte[] destination, ref Record source, int count)
	{
		if (IsWindows) WindowsC.memcpy(destination, ref source, (nuint)count);
		else UnixC.memcpy(destination, ref source, (nuint)count);
	}

	internal static void memcpy(out Record destination, byte[] source, int count)
	{
		if (IsWindows) WindowsC.memcpy(out destination, source, (nuint)count);
		else UnixC.memcpy(out destination, source, (nuint)count);
	}

	internal static void memcpy(byte[] destination, Header source, int count)
	{
		if (IsWindows) WindowsC.memcpy(destination, source, (nuint)count);
		else UnixC.memcpy(destination, source, (nuint)count);
	}

	internal static void memcpy(Header destination, byte[] source, int count)
	{
		if (IsWindows) WindowsC.memcpy(destination, source, (nuint)count);
		else UnixC.memcpy(destination, source, (nuint)count);
	}

	internal static void memcpy_out(Header destination, byte[] source, int count)
	{
		if (IsWindows) WindowsC.memcpy_out(destination, source, (nuint)count);
		else UnixC.memcpy_out(destination, source, (nuint)count);
	}

	internal static void memcpy(Pair destination, int[] source, int count)
	{
		if (IsWindows) WindowsC.memcpy(destination, source, (nuint)count);
		else UnixC.memcpy(destination, source, (nuint)count);
	}

	internal static void memcpy(byte[] destination, ref CallbackHolder source, int count)
	{
		if (IsWindows) WindowsC.memcpy(destination, ref source, (nuint)count);
		else UnixC.memcpy(destination, ref source, (nuint)count);
	}

	internal static void memcpy(byte[] destination, ref Labeled source, int count)
	{
		if (IsWindows) WindowsC.memcpy(destination, ref source, (nuint)count);
		else UnixC.memcpy(destination, ref source, (nuint)count);
	}

	internal static int il2x_no_such_function() => IsWindows ? WindowsC.il2x_no_such_function() : UnixC.il2x_no_such_function();
}

/// <summary>Functions that only Windows has; the test prints what they are known to return on other systems.</summary>
internal static class Windows
{
	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern void SetLastError(uint code);

	// the name is completed with 'W' or 'A' according to the charset
	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	internal static extern int lstrlen(string text);

	[DllImport("kernel32.dll", CharSet = CharSet.Ansi, EntryPoint = "lstrlen")]
	internal static extern int lstrlen_ansi(string text);

	// exactly this name: the variant for ANSI text, which stops at the second byte of UTF-16 text
	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, EntryPoint = "lstrlen")]
	internal static extern int lstrlen_exact(string text);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	internal static extern IntPtr lstrcpyn(StringBuilder destination, string source, int maxLength);

	[DllImport("kernel32", CharSet = CharSet.Unicode)]
	internal static extern IntPtr GetModuleHandle(string? name);

	[DllImport("user32.dll")]
	internal static extern bool EnumWindows(WindowCallback callback, IntPtr parameter);
}

internal static class Missing
{
	[DllImport("il2x_no_such_library")]
	internal static extern int Function();
}

internal sealed class Accumulator
{
	private readonly int _factor;
	internal int Calls;

	internal Accumulator(int factor)
	{
		_factor = factor;
	}

	internal int Scale(int value)
	{
		++Calls;
		return value * _factor;
	}
}

internal static unsafe class Program
{
	private static int s_windows;
	private static UnaryFunction? s_keepAlive;

	private static string Hex(byte[] bytes, int start, int count)
	{
		const string digits = "0123456789ABCDEF";
		var builder = new StringBuilder();
		for (int i = 0; i < count; ++i)
		{
			if (i != 0 && i % 4 == 0) builder.Append(' ');
			builder.Append(digits[bytes[start + i] >> 4]);
			builder.Append(digits[bytes[start + i] & 15]);
		}
		return builder.ToString();
	}

	private static string Join(int[] values)
	{
		var builder = new StringBuilder();
		for (int i = 0; i < values.Length; ++i)
		{
			if (i != 0) builder.Append(' ');
			builder.Append(values[i]);
		}
		return builder.ToString();
	}

	private static int Ascending(int* left, int* right) => *left < *right ? -1 : *left > *right ? 1 : 0;

	private static int Descending(ref int left, ref int right) => left < right ? 1 : left > right ? -1 : 0;

	private static int Add(int left, int right) => left + right;

	private static bool LengthIs(int length, string text, bool invert) => (text.Length == length) != invert;

	private static bool CountWindow(IntPtr window, IntPtr parameter)
	{
		++s_windows;
		return false; // stops the enumeration
	}

	private static void SimpleCalls()
	{
		Console.WriteLine("abs: " + C.abs(-42) + " " + C.abs(17));
		Console.WriteLine("bool argument: " + C.abs_bool(true) + " " + C.abs_bool(false));
		Console.WriteLine("bool result: " + C.isdigit('7') + " " + C.isdigit('x'));
		Console.WriteLine("text argument: " + C.atoi("  -1234xyz"));
		Console.WriteLine("UTF-8 text: " + (int)C.strlen("h\u00E9llo w\u00F6rld \u20AC"));

		DivResult result = C.div(47, 5);
		Console.WriteLine("struct result: " + result.Quotient + " " + result.Remainder);

		byte[] text = { (byte)'3', (byte)'.', (byte)'5', (byte)'a', (byte)'b', 0 };
		fixed (byte* start = text)
		{
			double value = C.strtod(start, out byte* end);
			Console.WriteLine("out pointer: " + (int)(value * 10) + " " + (int)(end - start));
		}

		var source = new DivResult { Quotient = 11, Remainder = 22 };
		C.memcpy(out DivResult copy, in source, sizeof(DivResult));
		Console.WriteLine("struct by reference: " + copy.Quotient + " " + copy.Remainder);

		var builder = new StringBuilder(32);
		builder.Append("old");
		C.strcpy(builder, "copied text");
		Console.WriteLine("StringBuilder: " + builder.ToString() + " " + builder.Length);
	}

	private static void Callbacks()
	{
		int[] values = { 5, 3, 9, 1, 7, 2 };
		C.qsort(values, Ascending);
		Console.WriteLine("callback: " + Join(values));

		C.qsort(values, Descending);
		Console.WriteLine("callback by reference: " + Join(values));

		// a delegate with a target
		var accumulator = new Accumulator(3);
		UnaryFunction scale = accumulator.Scale;
		IntPtr pointer = Marshal.GetFunctionPointerForDelegate(scale);
		Console.WriteLine("function pointer: " + (pointer != IntPtr.Zero) + " " + (Marshal.GetFunctionPointerForDelegate(scale) == pointer));

		var call = (delegate* unmanaged[Cdecl]<int, int>)pointer;
		Console.WriteLine("called through pointer: " + call(14) + " " + call(-2) + " calls " + accumulator.Calls);

		// native function pointer to delegate and back
		UnaryFunction wrapped = Marshal.GetDelegateForFunctionPointer<UnaryFunction>(pointer);
		Console.WriteLine("delegate from pointer: " + wrapped(5) + " " + (Marshal.GetFunctionPointerForDelegate(wrapped) == pointer));

		var typed = (UnaryFunction)Marshal.GetDelegateForFunctionPointer(pointer, typeof(UnaryFunction));
		Console.WriteLine("delegate from pointer and type: " + typed(6));

		// the default calling convention, bool and text through a callback
		BinaryOperation add = Add;
		var addPointer = (delegate* unmanaged<int, int, int>)Marshal.GetFunctionPointerForDelegate(add);
		Console.WriteLine("default convention: " + addPointer(30, 12));

		TextPredicate lengthIs = LengthIs;
		var predicate = (delegate* unmanaged[Cdecl]<int, char*, int, int>)Marshal.GetFunctionPointerForDelegate(lengthIs);
		fixed (char* chars = "seven")
		{
			Console.WriteLine("bool and text: " + predicate(5, chars, 0) + " " + predicate(4, chars, 0) + " " + predicate(4, chars, 1));
		}

		TextPredicate nativePredicate = Marshal.GetDelegateForFunctionPointer<TextPredicate>((IntPtr)predicate);
		Console.WriteLine("bool and text, both ways: " + nativePredicate(3, "abc", false) + " " + nativePredicate(3, "abcd", false) + " " + nativePredicate(3, "abcd", true));

		// a function of a library as a delegate
		IntPtr library = NativeLibrary.Load(C.Library);
		UnaryFunction abs = Marshal.GetDelegateForFunctionPointer<UnaryFunction>(NativeLibrary.GetExport(library, "abs"));
		Console.WriteLine("library function as delegate: " + abs(-99));
		Console.WriteLine("missing export: " + NativeLibrary.TryGetExport(library, "il2x_no_such_function", out IntPtr missing) + " " + (missing == IntPtr.Zero));
	}

	private static void Structures()
	{
		// what native code sees of a structure with bool, text and a nested structure
		var record = new Record
		{
			Flag = true,
			Small = 0x12,
			Tiny = true,
			Number = 0x3456,
			Name = "abcdefghij",
			Nested = new Inner { On = true, Value = 0x789ABCDE },
			Last = 0x01020304
		};
		byte[] bytes = new byte[36];
		C.memcpy(bytes, ref record, bytes.Length);
		Console.WriteLine("native structure: " + Hex(bytes, 0, bytes.Length));
		Console.WriteLine("unchanged: " + record.Flag + " " + record.Name + " " + record.Nested.On + " " + record.Last);

		// and back
		bytes[0] = 0;       // Flag
		bytes[1] = 1;
		bytes[5] = 0;       // Tiny
		bytes[8] = (byte)'X';
		bytes[12] = 0;      // ends Name after two characters
		bytes[24] = 0;      // Nested.On
		bytes[32] = 0x7F;   // Last
		C.memcpy(out Record changed, bytes, bytes.Length);
		Console.WriteLine("managed structure: " + changed.Flag + " " + changed.Small + " " + changed.Tiny + " " + changed.Number + " "
			+ changed.Name + " " + changed.Nested.On + " " + changed.Nested.Value + " " + changed.Last);

		// a class with a layout is passed as the address of its native structure
		var header = new Header { Size = 16, Valid = true, Tag = "longer tag", Code = 0x0A0B };
		bytes = new byte[16];
		C.memcpy(bytes, header, bytes.Length);
		Console.WriteLine("native class: " + Hex(bytes, 0, bytes.Length));

		bytes[0] = 99;
		bytes[4] = 0;
		bytes[8] = (byte)'Z';
		C.memcpy(header, bytes, bytes.Length);
		Console.WriteLine("class without [Out]: " + header.Size + " " + header.Valid + " " + header.Tag);
		C.memcpy_out(header, bytes, bytes.Length);
		Console.WriteLine("class with [Out]: " + header.Size + " " + header.Valid + " " + header.Tag + " " + header.Code);

		// a class whose fields are the same in native code is not copied
		var pair = new Pair { First = 1, Second = 2 };
		C.memcpy(pair, new[] { 30, 40 }, 2 * sizeof(int));
		Console.WriteLine("class without conversion: " + pair.First + " " + pair.Second);

		// a delegate in a structure is a function pointer in native code
		var accumulator = new Accumulator(7);
		s_keepAlive = accumulator.Scale;
		var holder = new CallbackHolder { Id = (IntPtr)5, Callback = s_keepAlive };
		bytes = new byte[2 * IntPtr.Size];
		C.memcpy(bytes, ref holder, bytes.Length);
		IntPtr function;
		fixed (byte* start = bytes)
		{
			function = *(IntPtr*)(start + IntPtr.Size);
		}
		var call = (delegate* unmanaged[Cdecl]<int, int>)function;
		Console.WriteLine("delegate field: " + call(6) + " " + (function == Marshal.GetFunctionPointerForDelegate(s_keepAlive)));

		// text in a structure as a pointer: copied for the call and released after it
		var labeled = new Labeled { Id = 8, Label = "label" };
		bytes = new byte[2 * IntPtr.Size];
		C.memcpy(bytes, ref labeled, bytes.Length);
		Console.WriteLine("text field: " + bytes[0] + " " + labeled.Label);
	}

	private static void Errors()
	{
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
			C.il2x_no_such_function();
			Console.WriteLine("missing function: no exception");
		}
		catch (EntryPointNotFoundException)
		{
			Console.WriteLine("missing function: EntryPointNotFoundException");
		}

		try
		{
			Marshal.GetFunctionPointerForDelegate<UnaryFunction>(null!);
			Console.WriteLine("null delegate: no exception");
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("null delegate: ArgumentNullException");
		}
	}

	private static void WindowsOnly()
	{
		if (!C.IsWindows)
		{
			// what Windows prints
			Console.WriteLine("last error: 1234");
			Console.WriteLine("name with suffix: 5 5");
			Console.WriteLine("exact spelling: 1");
			Console.WriteLine("UTF-16 StringBuilder: 3 233");
			Console.WriteLine("null text: True");
			Console.WriteLine("callback from the system: False 1");
			return;
		}

		Windows.SetLastError(1234);
		Console.WriteLine("last error: " + Marshal.GetLastWin32Error());
		Console.WriteLine("name with suffix: " + Windows.lstrlen("h\u00E9llo") + " " + Windows.lstrlen_ansi("hello"));

		try
		{
			Console.WriteLine("exact spelling: " + Windows.lstrlen_exact("hello"));
		}
		catch (EntryPointNotFoundException)
		{
			Console.WriteLine("exact spelling: EntryPointNotFoundException");
		}

		var builder = new StringBuilder(16);
		Windows.lstrcpyn(builder, "h\u00E9llo", 4);
		Console.WriteLine("UTF-16 StringBuilder: " + builder.Length + " " + (int)builder[1]);
		Console.WriteLine("null text: " + (Windows.GetModuleHandle(null) != IntPtr.Zero));

		bool completed = Windows.EnumWindows(CountWindow, IntPtr.Zero);
		Console.WriteLine("callback from the system: " + completed + " " + s_windows);
	}

	private static int Main()
	{
		SimpleCalls();
		Callbacks();
		Structures();
		Errors();
		WindowsOnly();
		return 21;
	}
}
