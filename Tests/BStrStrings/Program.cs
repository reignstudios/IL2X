using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

// BSTR, the strings of COM: UTF-16 text that is followed by a zero and has its length in bytes in front of
// it. Marshal.StringToBSTR, PtrToStringBSTR and FreeBSTR, and BStrStringMarshaller, which the code that the
// .NET SDK writes for [LibraryImport] and for COM interfaces uses for [MarshalAs(UnmanagedType.BStr)].
//
// The native code is BStrNative.c of this directory, which makes and releases its BSTRs the way native code
// of the platform does (SysAllocStringLen and SysFreeString on Windows). The test runner builds it with the
// compiler of the run and links it into the program. ExpectedOutput.txt is what the same program prints
// when it runs on .NET with the library as a DLL.

internal static unsafe partial class Program
{
	private const string Library = "BStrNative";

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int bstr_length(IntPtr text);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int bstr_sum(IntPtr text);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern IntPtr bstr_make(int count, int first, int zeroAt);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern void bstr_release(IntPtr text);

	// the same functions with the conversions written by the source generator
	[LibraryImport(Library, EntryPoint = "bstr_length")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
	private static partial int Length([MarshalAs(UnmanagedType.BStr)] string? text);

	[LibraryImport(Library, EntryPoint = "bstr_sum")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
	private static partial int Sum([MarshalAs(UnmanagedType.BStr)] string? text);

	[LibraryImport(Library, EntryPoint = "bstr_make")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
	[return: MarshalAs(UnmanagedType.BStr)]
	private static partial string? Make(int count, int first, int zeroAt);

	[LibraryImport(Library, EntryPoint = "bstr_twice")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
	[return: MarshalAs(UnmanagedType.BStr)]
	private static partial string? Twice([MarshalAs(UnmanagedType.BStr)] string? text);

	[LibraryImport(Library, EntryPoint = "bstr_out")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
	private static partial int Out(int count, [MarshalAs(UnmanagedType.BStr)] out string? result);

	[LibraryImport(Library, EntryPoint = "bstr_reverse")]
	[UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
	private static partial void Reverse([MarshalAs(UnmanagedType.BStr)] ref string? text);

	private static string Show(string? text)
	{
		if (text == null) return "null";
		return "'" + text.Replace("\0", "\\0") + "' (" + text.Length + ")";
	}

	private static string Letters(int count)
	{
		var chars = new char[count];
		for (int i = 0; i < count; i++) chars[i] = (char)('A' + i % 26);
		return new string(chars);
	}

	private static int SumOf(string text)
	{
		int sum = 0;
		foreach (char c in text) sum += c;
		return sum;
	}

	private static void MarshalMembers()
	{
		Console.WriteLine("Marshal:");

		IntPtr text = Marshal.StringToBSTR("héllo, wörld");
		Console.WriteLine("  bytes in front: " + *((uint*)text - 1) + ", zero behind: " + (((char*)text)[12] == '\0'));
		Console.WriteLine("  native code reads " + bstr_length(text) + " code units, sum " + bstr_sum(text));
		Console.WriteLine("  back: " + (Marshal.PtrToStringBSTR(text) == "héllo, wörld"));
		Marshal.FreeBSTR(text);

		text = Marshal.StringToBSTR("");
		Console.WriteLine("  empty: " + (text != 0) + ", " + bstr_length(text) + ", " + Show(Marshal.PtrToStringBSTR(text)));
		Marshal.FreeBSTR(text);

		text = Marshal.StringToBSTR("zero\0inside\0");
		Console.WriteLine("  with zeroes: " + bstr_length(text) + ", " + Show(Marshal.PtrToStringBSTR(text))
			+ ", up to the first: " + Show(Marshal.PtrToStringUni(text)));
		Marshal.ZeroFreeBSTR(text);

		Console.WriteLine("  null: " + (Marshal.StringToBSTR(null) == 0));
		Marshal.FreeBSTR(0);
		Marshal.ZeroFreeBSTR(0);
		try
		{
			Marshal.PtrToStringBSTR(0);
		}
		catch (ArgumentNullException e)
		{
			Console.WriteLine("  PtrToStringBSTR(0): " + e.GetType().Name + " " + e.ParamName);
		}

		// made by native code, released here; made here, released by native code
		text = bstr_make(30, 20, 7);
		Console.WriteLine("  of native code: " + Show(Marshal.PtrToStringBSTR(text)));
		Marshal.FreeBSTR(text);
		bstr_release(Marshal.StringToBSTR("released by native code"));

		int wrong = 0;
		for (int i = 0; i < 2000; i++)
		{
			string value = Letters(i % 300);
			IntPtr made = Marshal.StringToBSTR(value);
			if (bstr_length(made) != value.Length || bstr_sum(made) != SumOf(value) || Marshal.PtrToStringBSTR(made) != value) wrong++;
			if ((i & 1) == 0) Marshal.FreeBSTR(made);
			else bstr_release(made);
		}
		Console.WriteLine("  2000 made and released, wrong: " + wrong);
	}

	private static void MarshallerMembers()
	{
		Console.WriteLine("BStrStringMarshaller:");

		ushort* text = BStrStringMarshaller.ConvertToUnmanaged("marshaller");
		Console.WriteLine("  " + bstr_length((IntPtr)text) + ", " + Show(BStrStringMarshaller.ConvertToManaged(text)));
		BStrStringMarshaller.Free(text);
		Console.WriteLine("  null: " + (BStrStringMarshaller.ConvertToUnmanaged(null) == null) + ", " + Show(BStrStringMarshaller.ConvertToManaged(null)));
		BStrStringMarshaller.Free(null);

		// as an argument: in the buffer of the caller when it fits there
		Console.WriteLine("  buffer size: " + BStrStringMarshaller.ManagedToUnmanagedIn.BufferSize);
		Span<byte> buffer = stackalloc byte[BStrStringMarshaller.ManagedToUnmanagedIn.BufferSize];
		foreach (int length in new[] { 0, 1, 125, 126, 127, 500 })
		{
			string value = Letters(length);
			var marshaller = new BStrStringMarshaller.ManagedToUnmanagedIn();
			marshaller.FromManaged(value, buffer);
			ushort* argument = marshaller.ToUnmanaged();
			fixed (byte* start = buffer)
			{
				bool inBuffer = (byte*)argument >= start && (byte*)argument < start + buffer.Length;
				Console.WriteLine("  " + length + ": in the buffer " + inBuffer + ", " + bstr_length((IntPtr)argument)
					+ ", " + (bstr_sum((IntPtr)argument) == SumOf(value)));
			}
			marshaller.Free();
		}

		var none = new BStrStringMarshaller.ManagedToUnmanagedIn();
		none.FromManaged(null, buffer);
		Console.WriteLine("  null: " + (none.ToUnmanaged() == null));
		none.Free();
	}

	private static void Generated()
	{
		Console.WriteLine("[LibraryImport]:");

		Console.WriteLine("  length: " + Length("twelve chars") + ", " + Length("") + ", " + Length(null) + ", " + Length(Letters(1000)) + ", " + Length("a\0b"));
		Console.WriteLine("  sum: " + Sum("AB") + ", " + Sum(null) + ", " + (Sum(Letters(1000)) == SumOf(Letters(1000))));
		Console.WriteLine("  result: " + Show(Make(5, 0, -1)) + ", " + Show(Make(0, 0, -1)) + ", " + Show(Make(-1, 0, -1)) + ", " + Show(Make(6, 23, 2)));
		Console.WriteLine("  both: " + Show(Twice("ab")) + ", " + Show(Twice("")) + ", " + Show(Twice(null)) + ", " + Twice(Letters(200))!.Length);

		int count = Out(4, out string? result);
		Console.WriteLine("  out: " + count + " " + Show(result));
		count = Out(-1, out result);
		Console.WriteLine("  out: " + count + " " + Show(result));

		string? text = "forwards";
		Reverse(ref text);
		Console.WriteLine("  ref: " + Show(text));
		text = null;
		Reverse(ref text);
		Console.WriteLine("  ref: " + Show(text));

		int wrong = 0;
		for (int i = 0; i < 1000; i++)
		{
			string value = Letters(i % 200);
			string? twice = Twice(value);
			if (twice != value + value) wrong++;
			string? reversed = value;
			Reverse(ref reversed);
			Reverse(ref reversed);
			if (reversed != value) wrong++;
		}
		Console.WriteLine("  1000 calls, wrong: " + wrong);
	}

	private static void Main()
	{
		MarshalMembers();
		MarshallerMembers();
		Generated();
		Console.WriteLine("done");
	}
}
