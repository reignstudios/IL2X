using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

// The plain data types of System.Runtime.InteropServices.ComTypes: FILETIME, TYMED, DVASPECT, DATADIR, ADVF and
// FORMATETC. Programs that use the clipboard or drag and drop of Windows place them in their own structures
// and pass these to OLE; here DataNative.c plays the part of OLE.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

// a medium as programs declare it themselves: STGMEDIUM of .NET holds an object and needs built-in COM
[StructLayout(LayoutKind.Sequential)]
internal struct Medium
{
	public TYMED tymed;
	public IntPtr unionmember;
	public IntPtr pUnkForRelease;
}

// a format with an unsigned clipboard format, as programs declare it too
[StructLayout(LayoutKind.Sequential)]
internal struct Format
{
	public ushort cfFormat;
	public IntPtr ptd;
	public DVASPECT dwAspect;
	public int lindex;
	public TYMED tymed;
}

// the part of FILEDESCRIPTOR that has times
[StructLayout(LayoutKind.Sequential)]
internal struct FileDescription
{
	public uint Attributes;
	public FILETIME Created;
	public FILETIME Accessed;
	public FILETIME Written;
	public uint SizeHigh;
	public uint SizeLow;
}

internal static class Native
{
	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_format_size")]
	public static extern UIntPtr FormatSize();

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_medium_size")]
	public static extern UIntPtr MediumSize();

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_next_format")]
	public static extern int NextFormat(int index, out FORMATETC format);

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_next_format")]
	public static extern int NextFormat(int index, out Format format);

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_query")]
	public static extern int Query(ref FORMATETC format);

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_query")]
	public static extern int Query(in Format format);

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_get")]
	public static extern int Get(ref FORMATETC format, out Medium medium);

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_release")]
	public static extern void Release(ref Medium medium);

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_outstanding")]
	public static extern int Outstanding();

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_tymed_for")]
	public static extern TYMED TymedFor(DVASPECT aspect);

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_seconds")]
	public static extern double Seconds(FILETIME time);

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_describe")]
	public static extern void Describe(out FileDescription file);

	[DllImport("DataNative", CallingConvention = CallingConvention.Cdecl, EntryPoint = "data_day_after")]
	public static extern FILETIME DayAfter(FILETIME time);
}

internal static unsafe class Program
{
	private static string Result(int result) => result == 0 ? "ok" : "0x" + result.ToString("X8");

	private static string Show(FORMATETC format) =>
		format.cfFormat + " " + (format.ptd == IntPtr.Zero ? "no device" : "device") + " " + format.dwAspect + " " + format.lindex + " " + format.tymed;

	private static string Show(Format format) =>
		format.cfFormat + " " + (format.ptd == IntPtr.Zero ? "no device" : "device") + " " + format.dwAspect + " " + format.lindex + " " + format.tymed;

	// a FILETIME counts from January 1, 1601; a DateTime from January 1 of the year 1
	private static DateTime ToDateTime(FILETIME time)
	{
		long steps = ((long)time.dwHighDateTime << 32) | (uint)time.dwLowDateTime;
		return new DateTime(steps + 504911232000000000L, DateTimeKind.Utc);
	}

	private static FILETIME ToFileTime(DateTime time)
	{
		long steps = time.Ticks - 504911232000000000L;
		return new FILETIME { dwLowDateTime = (int)steps, dwHighDateTime = (int)(steps >> 32) };
	}

	private static string Show(DateTime time) =>
		time.Year + "-" + time.Month.ToString("00") + "-" + time.Day.ToString("00") + " " +
		time.Hour.ToString("00") + ":" + time.Minute.ToString("00") + ":" + time.Second.ToString("00");

	private static void Values()
	{
		Console.WriteLine("-- the values");

		Console.WriteLine((int)TYMED.TYMED_NULL + " " + (int)TYMED.TYMED_HGLOBAL + " " + (int)TYMED.TYMED_FILE + " " + (int)TYMED.TYMED_ISTREAM + " " +
			(int)TYMED.TYMED_ISTORAGE + " " + (int)TYMED.TYMED_GDI + " " + (int)TYMED.TYMED_MFPICT + " " + (int)TYMED.TYMED_ENHMF);
		Console.WriteLine((int)DVASPECT.DVASPECT_CONTENT + " " + (int)DVASPECT.DVASPECT_THUMBNAIL + " " + (int)DVASPECT.DVASPECT_ICON + " " + (int)DVASPECT.DVASPECT_DOCPRINT);
		Console.WriteLine((int)DATADIR.DATADIR_GET + " " + (int)DATADIR.DATADIR_SET);
		Console.WriteLine((int)ADVF.ADVF_NODATA + " " + (int)ADVF.ADVF_PRIMEFIRST + " " + (int)ADVF.ADVF_ONLYONCE + " " + (int)ADVF.ADVFCACHE_NOHANDLER + " " +
			(int)ADVF.ADVFCACHE_FORCEBUILTIN + " " + (int)ADVF.ADVFCACHE_ONSAVE + " " + (int)ADVF.ADVF_DATAONSTOP);

		// they are sets of flags, DATADIR is not
		Console.WriteLine(TYMED.TYMED_NULL + ", " + (TYMED.TYMED_HGLOBAL | TYMED.TYMED_ISTREAM) + ", " + (TYMED)3 + ", " + (TYMED)128);
		Console.WriteLine((DVASPECT.DVASPECT_CONTENT | DVASPECT.DVASPECT_ICON) + ", " + (DVASPECT)0);
		Console.WriteLine(DATADIR.DATADIR_SET + ", " + (DATADIR)3);
		Console.WriteLine((ADVF.ADVF_ONLYONCE | ADVF.ADVF_NODATA) + ", " + ADVF.ADVF_DATAONSTOP);
		Console.WriteLine((TYMED.TYMED_HGLOBAL | TYMED.TYMED_FILE).HasFlag(TYMED.TYMED_FILE) + " " + Enum.IsDefined(typeof(TYMED), 64) + " " + Enum.IsDefined(typeof(DATADIR), 3));
		Console.WriteLine(Enum.Parse<TYMED>("TYMED_GDI, TYMED_FILE") + " " + (int)Enum.Parse<DVASPECT>("DVASPECT_DOCPRINT"));

		// sizes: the structures are as large as the ones of C
		Console.WriteLine(sizeof(FILETIME) + " " + Marshal.SizeOf<FILETIME>() + " " + sizeof(TYMED) + " " + sizeof(DVASPECT) + " " + sizeof(DATADIR) + " " + sizeof(ADVF));
		Console.WriteLine((sizeof(FORMATETC) == (int)Native.FormatSize()) + " " + (Marshal.SizeOf<FORMATETC>() == (int)Native.FormatSize()) + " " +
			(sizeof(Format) == sizeof(FORMATETC)) + " " + (sizeof(Medium) == (int)Native.MediumSize()) + " " + (sizeof(FORMATETC) == (IntPtr.Size == 8 ? 32 : 20)));
		Console.WriteLine(typeof(FORMATETC).FullName + " " + typeof(FILETIME).IsValueType + " " + typeof(TYMED).IsEnum + " " + Enum.GetUnderlyingType(typeof(DVASPECT)).Name);
	}

	private static void Formats()
	{
		Console.WriteLine("-- formats");

		for (int i = 0; ; i++)
		{
			if (Native.NextFormat(i, out FORMATETC format) != 0) break;
			Native.NextFormat(i, out Format same);
			Console.WriteLine(i + ": " + Show(format) + " | " + Show(same));
		}

		var text = new FORMATETC { cfFormat = 13, dwAspect = DVASPECT.DVASPECT_CONTENT, lindex = -1, tymed = TYMED.TYMED_HGLOBAL | TYMED.TYMED_ISTREAM };
		Console.WriteLine("text: " + Result(Native.Query(ref text)));

		text.tymed = TYMED.TYMED_ISTORAGE;
		Console.WriteLine("text as a storage: " + Result(Native.Query(ref text)));

		text.tymed = TYMED.TYMED_HGLOBAL;
		text.dwAspect = DVASPECT.DVASPECT_THUMBNAIL;
		Console.WriteLine("text as a thumbnail: " + Result(Native.Query(ref text)));

		var files = new Format { cfFormat = 15, dwAspect = DVASPECT.DVASPECT_CONTENT, lindex = -1, tymed = TYMED.TYMED_FILE };
		Console.WriteLine("files: " + Result(Native.Query(in files)));

		// a registered format has a number above 0xC000: negative in the short of FORMATETC
		var registered = new Format { cfFormat = 49161, dwAspect = DVASPECT.DVASPECT_ICON, lindex = 2, tymed = TYMED.TYMED_ISTREAM };
		Console.WriteLine("registered: " + Result(Native.Query(in registered)));
		var signed = new FORMATETC { cfFormat = unchecked((short)49161), dwAspect = DVASPECT.DVASPECT_ICON, lindex = 2, tymed = TYMED.TYMED_ISTREAM };
		Console.WriteLine("registered, signed: " + Result(Native.Query(ref signed)) + " " + signed.cfFormat + " " + (ushort)signed.cfFormat);

		var unknown = new Format { cfFormat = 2, dwAspect = DVASPECT.DVASPECT_CONTENT, lindex = -1, tymed = TYMED.TYMED_GDI };
		Console.WriteLine("unknown: " + Result(Native.Query(in unknown)));

		Console.WriteLine(Native.TymedFor(DVASPECT.DVASPECT_CONTENT) + " | " + Native.TymedFor(DVASPECT.DVASPECT_ICON));
	}

	private static void Media()
	{
		Console.WriteLine("-- media");

		var text = new FORMATETC { cfFormat = 13, dwAspect = DVASPECT.DVASPECT_CONTENT, lindex = -1, tymed = TYMED.TYMED_HGLOBAL };
		int result = Native.Get(ref text, out Medium medium);
		Console.WriteLine(Result(result) + " " + medium.tymed + " " + (medium.unionmember != IntPtr.Zero) + " " + (medium.pUnkForRelease == IntPtr.Zero) + " " + Native.Outstanding());
		Console.WriteLine("[" + Marshal.PtrToStringUni(medium.unionmember) + "]");

		// what Avalonia does when it is done with a medium (ReleaseStgMedium)
		Native.Release(ref medium);
		Console.WriteLine(medium.tymed + " " + (medium.unionmember == IntPtr.Zero) + " " + Native.Outstanding());

		// releasing an empty medium does nothing
		Native.Release(ref medium);
		Console.WriteLine(medium.tymed + " " + Native.Outstanding());

		text.tymed = TYMED.TYMED_FILE;
		result = Native.Get(ref text, out medium);
		Console.WriteLine(Result(result) + " " + medium.tymed + " " + (medium.unionmember == IntPtr.Zero) + " " + Native.Outstanding());

		for (int i = 0; i != 100; ++i)
		{
			text.tymed = TYMED.TYMED_HGLOBAL;
			Native.Get(ref text, out medium);
			Native.Release(ref medium);
		}
		Console.WriteLine("after 100: " + Native.Outstanding());
	}

	private static void Times()
	{
		Console.WriteLine("-- times");

		Native.Describe(out FileDescription file);
		Console.WriteLine(file.Attributes + " " + file.SizeHigh + " " + file.SizeLow);
		Console.WriteLine(file.Created.dwHighDateTime + " " + file.Created.dwLowDateTime + " " + Show(ToDateTime(file.Created)));
		Console.WriteLine(file.Accessed.dwHighDateTime + " " + file.Accessed.dwLowDateTime + " " + Show(ToDateTime(file.Accessed)));
		Console.WriteLine(file.Written.dwHighDateTime + " " + file.Written.dwLowDateTime + " " + Show(ToDateTime(file.Written)));

		// by value, there and back
		FILETIME next = Native.DayAfter(file.Written);
		Console.WriteLine(Show(ToDateTime(next)) + " " + Show(ToDateTime(Native.DayAfter(file.Created))));

		FILETIME made = ToFileTime(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc));
		Console.WriteLine(made.dwHighDateTime + " " + made.dwLowDateTime + " " + Native.Seconds(made).ToString("F0") + " " + Native.Seconds(default).ToString("F0"));

		// in an array and in memory the halves follow each other
		FILETIME[] times = { file.Created, made };
		fixed (FILETIME* first = times)
		{
			int* numbers = (int*)first;
			Console.WriteLine((numbers[0] == file.Created.dwLowDateTime) + " " + (numbers[1] == file.Created.dwHighDateTime) + " " + (numbers[3] == made.dwHighDateTime));
		}

		Console.WriteLine(made.Equals(ToFileTime(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc))) + " " + made.Equals(next));
	}

	private static void Main()
	{
		Values();
		Formats();
		Media();
		Times();
	}
}
