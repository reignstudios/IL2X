using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Text;

// A static library that is part of the program: the NativeLibrary item of the project names it and the
// DirectPInvoke item binds the P/Invoke methods of 'SuiteNative' to it when the program is linked, as in
// .NET Native AOT. Nothing is looked up when the program runs, and there is no SuiteNative file next to it.
//
// The library is SuiteNative.c of this directory, which the test runner builds with the compiler of the run.
// Its functions are imported twice: by [DllImport] methods, whose arguments IL2X converts, and by
// [LibraryImport] methods, whose conversions the C# compiler writes.
// ExpectedOutput.txt is what the same program prints when it runs on .NET with the library as a DLL.

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate int UnaryFunction(int value);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate int Combine(int total, int value);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void ReceiveText([MarshalAs(UnmanagedType.LPWStr)] string text, int length);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate int UseFunction(UnaryFunction function, int value);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate UnaryFunction? ProvideFunction();

[StructLayout(LayoutKind.Sequential)]
internal struct Point
{
	public int X;
	public int Y;
}

// what [DllImport] converts: a bool of one byte and text in the structure itself
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
internal struct Record
{
	public double Value;
	[MarshalAs(UnmanagedType.U1)] public bool Flag;
	public short Code;
	public int Count;
	[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 4)] public string Tag;
}

// the same structure as native code has it, which needs no conversion
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct NativeRecord
{
	public double Value;
	public byte Flag;
	public short Code;
	public int Count;
	public fixed byte Tag[4];
}

// a stream of the library, closed when the handle is released
internal sealed class StreamHandle : SafeHandle
{
	public StreamHandle() : base(IntPtr.Zero, true)
	{
	}

	public StreamHandle(IntPtr stream) : base(IntPtr.Zero, true)
	{
		SetHandle(stream);
	}

	public override bool IsInvalid => handle == IntPtr.Zero;

	protected override bool ReleaseHandle()
	{
		Classic.suite_close(handle);
		return true;
	}
}

// text the library owns: read, never released
[CustomMarshaller(typeof(string), MarshalMode.ManagedToUnmanagedOut, typeof(LibraryTextMarshaller))]
internal static unsafe class LibraryTextMarshaller
{
	public static string? ConvertToManaged(byte* unmanaged) => Marshal.PtrToStringUTF8((IntPtr)unmanaged);
}

/// <summary>The library through [DllImport].</summary>
internal static unsafe class Classic
{
	private const string Library = "SuiteNative";

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_add(int left, int right);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern double suite_scale(double value, float factor);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern long suite_multiply(long left, int right);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_next();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void suite_divide(int numerator, int denominator, out int quotient, out int remainder);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_swap(ref int left, ref int right);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern bool suite_is_even(int value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_flags(bool wide, [MarshalAs(UnmanagedType.U1)] bool narrow);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	[return: MarshalAs(UnmanagedType.U1)]
	internal static extern bool suite_not([MarshalAs(UnmanagedType.U1)] bool flag);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
	internal static extern int suite_utf16_length(string? text);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_utf16_last([MarshalAs(UnmanagedType.LPWStr)] string text);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_utf8_length([MarshalAs(UnmanagedType.LPUTF8Str)] string? text);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_utf8_last([MarshalAs(UnmanagedType.LPUTF8Str)] string text);

	// text without a charset is ANSI text
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "suite_utf8_length")]
	internal static extern int suite_ansi_length(string text);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
	internal static extern int suite_utf16_upper(string text, StringBuilder buffer, int capacity);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, EntryPoint = "suite_utf16_upper")]
	internal static extern int suite_utf16_upper_array(string text, [Out] char[] buffer, int capacity);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr suite_name();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_sum(int[] values, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void suite_fill([Out] int[] values, int count, int first);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_count_set(byte[] flags, int count);

	// arrays whose elements are converted: native code gets a copy, which is copied back for [Out] only
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_count_true(bool[]? flags, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_count_variant([MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.VariantBool)] bool[] flags, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "suite_count_set")]
	internal static extern int suite_count_set_bool([MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U1)] bool[] flags, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void suite_invert(bool[] flags, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "suite_invert")]
	internal static extern void suite_invert_back([In, Out] bool[] flags, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_first_flags([Out] bool[] flags, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_total_length(string?[]? texts, int count);

	// what the method says about the elements comes before the charset
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, EntryPoint = "suite_total_length")]
	internal static extern int suite_total_length_narrow([MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPStr)] string?[] texts, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
	internal static extern int suite_total_length16(string?[] texts, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void suite_upper_texts(string?[] texts, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "suite_upper_texts")]
	internal static extern void suite_upper_texts_back([In, Out] string?[] texts, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "suite_upper_texts16")]
	internal static extern void suite_upper_texts16_back([In, Out, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr)] string?[] texts, int count);

	// without a charset the characters are ANSI characters: one byte each
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_upper_chars(char[] chars, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "suite_upper_chars")]
	internal static extern int suite_upper_chars_back([In, Out] char[] chars, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern Point suite_make_point(int x, int y);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_manhattan(Point point);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void suite_move(ref Point point, int dx, int dy);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern double suite_record_total(in Record record);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void suite_record_next(ref Record record);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_apply(UnaryFunction function, int value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_accumulate(int[] values, int count, Combine combine);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr suite_doubler();

	// a function native code returns: the marshalling makes the delegate that calls it
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "suite_doubler")]
	internal static extern UnaryFunction suite_doubler_delegate();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern UnaryFunction? suite_pick(int which);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void suite_pick_out(int which, out UnaryFunction? function);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern UnaryFunction? suite_same(UnaryFunction? function);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_with_doubler(UseFunction use, int value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_ask(ProvideFunction provide, int value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void suite_describe(int value, ReceiveText receive);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
	internal static extern int suite_fail(int code);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr suite_open(int first);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_read(StreamHandle stream);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_close(IntPtr stream);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int suite_open_count();

	// a handle native code returns: the marshalling makes the object for it
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "suite_open")]
	internal static extern StreamHandle suite_open_handle(int first);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern bool suite_create(int first, out StreamHandle stream);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern bool suite_reopen(ref StreamHandle stream, int first);
}

/// <summary>The library through [LibraryImport].</summary>
internal static unsafe partial class Generated
{
	private const string Library = "SuiteNative";

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_add(int left, int right);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial double suite_scale(double value, float factor);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial long suite_multiply(long left, int right);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_next();

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial void suite_divide(int numerator, int denominator, out int quotient, out int remainder);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_swap(ref int left, ref int right);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static partial bool suite_is_even(int value);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_flags([MarshalAs(UnmanagedType.Bool)] bool wide, [MarshalAs(UnmanagedType.U1)] bool narrow);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	[return: MarshalAs(UnmanagedType.U1)]
	internal static partial bool suite_not([MarshalAs(UnmanagedType.U1)] bool flag);

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf16)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_utf16_length(string? text);

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf16)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_utf16_last(string text);

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_utf8_length(string? text);

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_utf8_last(string text);

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf16)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_utf16_upper(string text, Span<char> buffer, int capacity);

	[LibraryImport(Library, EntryPoint = "suite_utf16_upper", StringMarshalling = StringMarshalling.Utf16)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_utf16_upper_array(string text, [Out] char[] buffer, int capacity);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	[return: MarshalUsing(typeof(LibraryTextMarshaller))]
	internal static partial string? suite_name();

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_total_length(string?[] texts, int count);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_sum(int[] values, int count);

	[LibraryImport(Library, EntryPoint = "suite_sum")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_sum_span(ReadOnlySpan<int> values, int count);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial void suite_fill([Out] int[] values, int count, int first);

	[LibraryImport(Library, EntryPoint = "suite_fill")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial void suite_fill_span(Span<int> values, int count, int first);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_count_set([MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U1)] bool[] flags, int count);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial Point suite_make_point(int x, int y);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_manhattan(Point point);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial void suite_move(ref Point point, int dx, int dy);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial double suite_record_total(in NativeRecord record);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial void suite_record_next(ref NativeRecord record);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_apply(delegate* unmanaged[Cdecl]<int, int> function, int value);

	[LibraryImport(Library, EntryPoint = "suite_apply")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_apply_delegate(UnaryFunction function, int value);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_accumulate(int[] values, int count, delegate* unmanaged[Cdecl]<int, int, int> combine);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial delegate* unmanaged[Cdecl]<int, int> suite_doubler();

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial void suite_describe(int value, delegate* unmanaged[Cdecl]<ushort*, int, void> receive);

	[LibraryImport(Library, SetLastError = true)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_fail(int code);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial StreamHandle suite_open(int first);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static partial bool suite_create(int first, out StreamHandle stream);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_read(StreamHandle stream);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int suite_open_count();

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static int Triple(int value) => value * 3;

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static int Larger(int total, int value) => value > total ? value : total;

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static void Receive(ushort* text, int length) => Program.Received = new string((char*)text, 0, length) + "/" + length;
}

internal static unsafe class Program
{
	internal static string Received = "";

	private static int Square(int value) => value * value;

	private static int Sum(int total, int value) => total + value;

	private static void Receive(string text, int length) => Received = text + "/" + length;

	private static string Join(int[] values)
	{
		string text = "";
		for (int i = 0; i < values.Length; ++i) text += (i == 0 ? "" : " ") + values[i];
		return text;
	}

	private static void Values()
	{
		Console.WriteLine("values: " + Classic.suite_add(40, 2) + " " + Classic.suite_scale(1.5, 4f) + " " + Classic.suite_multiply(3000000000L, -3));
		Console.WriteLine("values, generated: " + Generated.suite_add(40, 2) + " " + Generated.suite_scale(1.5, 4f) + " " + Generated.suite_multiply(3000000000L, -3));

		// one library, whichever method calls it
		Console.WriteLine("state of the library: " + Classic.suite_next() + " " + Generated.suite_next() + " " + Classic.suite_next());

		Classic.suite_divide(47, 5, out int quotient, out int remainder);
		int left = 3, right = 10;
		int difference = Classic.suite_swap(ref left, ref right);
		Console.WriteLine("out, ref: " + quotient + " " + remainder + " " + left + " " + right + " " + difference);

		Generated.suite_divide(-47, 5, out quotient, out remainder);
		difference = Generated.suite_swap(ref left, ref right);
		Console.WriteLine("out, ref, generated: " + quotient + " " + remainder + " " + left + " " + right + " " + difference);

		Console.WriteLine("bool: " + Classic.suite_is_even(4) + " " + Classic.suite_is_even(7) + " " + Classic.suite_flags(true, true) + " " + Classic.suite_flags(false, true)
			+ " " + Classic.suite_not(true) + " " + Classic.suite_not(false));
		Console.WriteLine("bool, generated: " + Generated.suite_is_even(4) + " " + Generated.suite_is_even(7) + " " + Generated.suite_flags(true, true) + " " + Generated.suite_flags(false, true)
			+ " " + Generated.suite_not(true) + " " + Generated.suite_not(false));
	}

	private static void Text()
	{
		const string text = "h\u00E9llo \u4E16\u754C";
		Console.WriteLine("utf16: " + Classic.suite_utf16_length(text) + " " + Classic.suite_utf16_length("") + " " + Classic.suite_utf16_length(null) + " " + Classic.suite_utf16_last(text));
		Console.WriteLine("utf16, generated: " + Generated.suite_utf16_length(text) + " " + Generated.suite_utf16_length("") + " " + Generated.suite_utf16_length(null) + " " + Generated.suite_utf16_last(text));
		Console.WriteLine("utf8: " + Classic.suite_utf8_length(text) + " " + Classic.suite_utf8_length("") + " " + Classic.suite_utf8_length(null) + " " + Classic.suite_utf8_last(text) + " " + Classic.suite_ansi_length("ansi"));
		Console.WriteLine("utf8, generated: " + Generated.suite_utf8_length(text) + " " + Generated.suite_utf8_length("") + " " + Generated.suite_utf8_length(null) + " " + Generated.suite_utf8_last(text));

		var builder = new StringBuilder(16);
		int length = Classic.suite_utf16_upper("mixed Case \u00E9", builder, 16);
		char[] letters = new char[8];
		int cut = Classic.suite_utf16_upper_array("truncated here", letters, letters.Length);
		Console.WriteLine("buffer: " + length + " " + builder.ToString().Substring(0, 10) + " " + (int)builder[11] + " " + cut + " " + new string(letters, 0, cut));

		Span<char> span = stackalloc char[16];
		length = Generated.suite_utf16_upper("mixed Case \u00E9", span, span.Length);
		cut = Generated.suite_utf16_upper_array("truncated here", letters, letters.Length);
		Console.WriteLine("buffer, generated: " + length + " " + span.Slice(0, 10).ToString() + " " + (int)span[11] + " " + cut + " " + new string(letters, 0, cut));

		Console.WriteLine("text of the library: " + Marshal.PtrToStringUTF8(Classic.suite_name()) + " " + (Classic.suite_name() == Classic.suite_name()));
		Console.WriteLine("text of the library, generated: " + Generated.suite_name());

		string?[] texts = new string?[4];
		texts[0] = "one";
		texts[1] = "";
		texts[3] = "thr\u00E9e";
		Console.WriteLine("array of text, generated: " + Generated.suite_total_length(texts, texts.Length));
	}

	private static void Arrays()
	{
		int[] values = new int[5];
		Classic.suite_fill(values, values.Length, 10);
		Console.WriteLine("arrays: " + Join(values) + " " + Classic.suite_sum(values, values.Length) + " " + Classic.suite_sum(values, 2));

		Generated.suite_fill(values, values.Length, -2);
		Span<int> span = stackalloc int[3];
		Generated.suite_fill_span(span, span.Length, 7);
		Console.WriteLine("arrays, generated: " + Join(values) + " " + Generated.suite_sum(values, values.Length) + " " + Generated.suite_sum_span(span, span.Length) + " " + span[2]);

		byte[] bytes = new byte[4];
		bytes[1] = 1;
		bytes[3] = 200;
		bool[] flags = new bool[4];
		flags[0] = true;
		flags[2] = true;
		flags[3] = true;
		Console.WriteLine("flags: " + Classic.suite_count_set(bytes, bytes.Length) + " " + Generated.suite_count_set(flags, flags.Length));

		// bool is one byte in the program and four in the library (or two, or one, where the method says so)
		bool[] bools = new bool[5];
		bools[0] = true;
		bools[3] = true;
		Console.WriteLine("array of bool: " + Classic.suite_count_true(bools, bools.Length) + " " + Classic.suite_count_true(null, 0) + " " + Classic.suite_count_true(new bool[0], 0)
			+ " " + Classic.suite_count_variant(bools, bools.Length) + " " + Classic.suite_count_set_bool(bools, bools.Length));

		// what the library changes comes back with [Out] only, and with [Out] alone nothing goes in
		Classic.suite_invert(bools, bools.Length);
		string unchanged = Join(bools);
		Classic.suite_invert_back(bools, bools.Length);
		string inverted = Join(bools);
		int before = Classic.suite_first_flags(bools, bools.Length);
		Console.WriteLine("array of bool, in / in and out / out: " + unchanged + " " + inverted + " " + Join(bools) + " " + before);

		string?[] texts = new string?[4];
		texts[0] = "one";
		texts[1] = "";
		texts[3] = "three";
		Console.WriteLine("array of text: " + Classic.suite_total_length(texts, texts.Length) + " " + Classic.suite_total_length(null, 0) + " " + Classic.suite_total_length(new string?[0], 0));

		Classic.suite_upper_texts(texts, texts.Length);
		string same = Join(texts);
		Classic.suite_upper_texts_back(texts, texts.Length);
		string upper = Join(texts);
		int narrow = Classic.suite_total_length_narrow(texts, texts.Length);
		texts[0] = "wid\u00E9";
		texts[3] = "thr\u00E9e \u4E16\u754C";
		int wide = Classic.suite_total_length16(texts, texts.Length);
		Classic.suite_upper_texts16_back(texts, texts.Length);
		Console.WriteLine("array of text, in / in and out: " + same + " " + upper + " " + narrow + " " + wide
			+ " " + texts[0]!.Substring(0, 3) + (int)texts[0]![3] + " " + texts[1]!.Length + " " + (texts[2] == null) + " " + texts[3]!.Substring(0, 3) + (int)texts[3]![3] + (int)texts[3]![7]);

		char[] chars = "mixed Case".ToCharArray();
		int changed = Classic.suite_upper_chars(chars, chars.Length);
		string kept = new string(chars);
		int changedBack = Classic.suite_upper_chars_back(chars, chars.Length);
		Console.WriteLine("array of characters: " + changed + " " + kept + " " + changedBack + " " + new string(chars));
	}

	private static string Join(bool[] values)
	{
		string text = "";
		for (int i = 0; i < values.Length; ++i) text += values[i] ? "1" : "0";
		return text;
	}

	private static string Join(string?[] values)
	{
		string text = "";
		for (int i = 0; i < values.Length; ++i) text += (i == 0 ? "" : "|") + (values[i] ?? "(null)");
		return text;
	}

	private static void Structures()
	{
		Point point = Classic.suite_make_point(3, -4);
		Classic.suite_move(ref point, 10, 10);
		Console.WriteLine("structure: " + point.X + " " + point.Y + " " + Classic.suite_manhattan(Classic.suite_make_point(-3, -4)));

		point = Generated.suite_make_point(5, -6);
		Generated.suite_move(ref point, -10, 1);
		Console.WriteLine("structure, generated: " + point.X + " " + point.Y + " " + Generated.suite_manhattan(point));

		var record = new Record { Value = 1.25, Flag = true, Code = -2, Count = 7, Tag = "abcdef" };
		double total = Classic.suite_record_total(in record);
		Classic.suite_record_next(ref record);
		Console.WriteLine("converted structure: " + total + " " + record.Value + " " + record.Flag + " " + record.Code + " " + record.Count + " " + record.Tag);

		var native = new NativeRecord { Value = 1.25, Flag = 1, Code = -2, Count = 7 };
		native.Tag[0] = (byte)'a';
		native.Tag[1] = (byte)'b';
		total = Generated.suite_record_total(in native);
		Generated.suite_record_next(ref native);
		Console.WriteLine("structure as it is, generated: " + total + " " + native.Value + " " + native.Flag + " " + native.Code + " " + native.Count + " " + (char)native.Tag[0] + (char)native.Tag[1]);
	}

	private static void Callbacks()
	{
		int[] values = new int[4];
		values[0] = 4; values[1] = 9; values[2] = -3; values[3] = 6;

		Console.WriteLine("callback: " + Classic.suite_apply(Square, 7) + " " + Classic.suite_accumulate(values, values.Length, Sum));
		Console.WriteLine("callback, generated: " + Generated.suite_apply(&Generated.Triple, 7) + " " + Generated.suite_apply_delegate(Square, 8)
			+ " " + Generated.suite_accumulate(values, values.Length, &Generated.Larger));

		UnaryFunction doubler = Marshal.GetDelegateForFunctionPointer<UnaryFunction>(Classic.suite_doubler());
		delegate* unmanaged[Cdecl]<int, int> pointer = Generated.suite_doubler();
		Console.WriteLine("function of the library: " + doubler(21) + " " + pointer(-8) + " " + ((IntPtr)pointer == Classic.suite_doubler()));

		Classic.suite_describe(4711, Receive);
		string classic = Received;
		Generated.suite_describe(0, &Generated.Receive);
		Console.WriteLine("text for a callback: " + classic + " " + Received);

		// a delegate as the result and as an out argument; no function is no delegate
		UnaryFunction returned = Classic.suite_doubler_delegate();
		UnaryFunction? picked = Classic.suite_pick(1);
		Classic.suite_pick_out(1, out UnaryFunction? stored);
		Classic.suite_pick_out(0, out UnaryFunction? none);
		Console.WriteLine("delegate as the result and out: " + returned(21) + " " + picked!(-4) + " " + (Classic.suite_pick(0) == null) + " " + stored!(8) + " " + (none == null));

		// there and back: a delegate of the program comes back as itself, a function of the library as itself
		UnaryFunction square = Square;
		UnaryFunction? same = Classic.suite_same(square);
		UnaryFunction? again = Classic.suite_same(returned);
		Console.WriteLine("delegate there and back: " + same!(9) + " " + ReferenceEquals(same, square) + " " + again!(9) + " " + (Classic.suite_same(null) == null)
			+ " " + (Marshal.GetFunctionPointerForDelegate(again) == Classic.suite_doubler())
			+ " " + ReferenceEquals(Marshal.GetDelegateForFunctionPointer<UnaryFunction>(Marshal.GetFunctionPointerForDelegate(square)), square));

		// a function of the library as an argument of a callback, and as the result of one
		Console.WriteLine("delegate for a callback: " + Classic.suite_with_doubler(UseTwice, 5) + " " + Classic.suite_ask(Provide, 6) + " " + Classic.suite_ask(ProvideNothing, 6));
	}

	private static int UseTwice(UnaryFunction function, int value) => function(function(value));

	private static UnaryFunction? Provide() => Square;

	private static UnaryFunction? ProvideNothing() => null;

	private static void Errors()
	{
		// read before anything is printed: the console of .NET calls functions that store their error as well
		int result = Classic.suite_fail(1234);
		int stored = Marshal.GetLastPInvokeError();
		int generatedResult = Generated.suite_fail(77);
		int generatedStored = Marshal.GetLastPInvokeError();
		Console.WriteLine("last error: " + result + " " + stored + " " + generatedResult + " " + generatedStored);
	}

	private static void Handles()
	{
		var stream = new StreamHandle(Classic.suite_open(100));
		Console.WriteLine("handle: " + Classic.suite_read(stream) + " " + Classic.suite_read(stream) + " " + Classic.suite_open_count());

		StreamHandle generated = Generated.suite_open(5);
		bool created = Generated.suite_create(50, out StreamHandle second);
		bool refused = Generated.suite_create(-1, out StreamHandle none);
		Console.WriteLine("handle, generated: " + Generated.suite_read(generated) + " " + Generated.suite_read(generated) + " " + created + " " + Generated.suite_read(second)
			+ " " + refused + " " + none.IsInvalid + " " + Generated.suite_open_count());

		stream.Dispose();
		generated.Dispose();
		second.Dispose();
		none.Dispose();
		Console.WriteLine("handles released: " + Classic.suite_open_count());

		// the same through [DllImport]: as the result, as an out argument, and as a ref argument, where the
		// object of the caller stays unless the library stored another handle
		StreamHandle returned = Classic.suite_open_handle(200);
		created = Classic.suite_create(60, out StreamHandle stored);
		refused = Classic.suite_create(-1, out StreamHandle invalid);
		Console.WriteLine("handle as the result and out: " + Classic.suite_read(returned) + " " + Classic.suite_read(returned) + " " + returned.IsInvalid + " " + created + " " + Classic.suite_read(stored)
			+ " " + refused + " " + invalid.IsInvalid + " " + Classic.suite_open_count());

		StreamHandle before = stored;
		bool kept = Classic.suite_reopen(ref stored, -1);
		bool same = ReferenceEquals(before, stored);
		bool reopened = Classic.suite_reopen(ref stored, 7);
		Console.WriteLine("handle as ref: " + kept + " " + same + " " + reopened + " " + ReferenceEquals(before, stored) + " " + Classic.suite_read(stored) + " " + Classic.suite_open_count());

		// the library closed the stream of the object that was replaced
		before.SetHandleAsInvalid();
		before.Dispose();
		returned.Dispose();
		stored.Dispose();
		invalid.Dispose();
		Console.WriteLine("handles released: " + Classic.suite_open_count());
	}

	private static int Main()
	{
		Values();
		Text();
		Arrays();
		Structures();
		Callbacks();
		Errors();
		Handles();
		return 31;
	}
}
