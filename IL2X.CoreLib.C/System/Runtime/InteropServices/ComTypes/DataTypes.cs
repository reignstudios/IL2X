namespace System.Runtime.InteropServices.ComTypes
{
	// The plain data types of OLE data transfer (the clipboard, drag and drop): enumerations and structures a
	// program places in its own structures and passes to native code as they are.
	//
	// Not here: the interfaces of this namespace (IDataObject, IStream, ...) and the structures that hold an
	// object or a string (STGMEDIUM, STATSTG, STATDATA). They belong to built-in COM, which IL2X does not have;
	// a program declares them itself with pointers, or uses [GeneratedComInterface].

	/// <summary>A time as Windows files have it: the 100 nanosecond steps since January 1, 1601 (UTC), in two halves.</summary>
	[StructLayout(LayoutKind.Sequential)]
	public struct FILETIME
	{
		public int dwLowDateTime;
		public int dwHighDateTime;
	}

	/// <summary>The kind of storage data is handed over in.</summary>
	[Flags]
	public enum TYMED
	{
		TYMED_HGLOBAL = 1,
		TYMED_FILE = 2,
		TYMED_ISTREAM = 4,
		TYMED_ISTORAGE = 8,
		TYMED_GDI = 16,
		TYMED_MFPICT = 32,
		TYMED_ENHMF = 64,
		TYMED_NULL = 0
	}

	/// <summary>The view of an object that is asked for.</summary>
	[Flags]
	public enum DVASPECT
	{
		DVASPECT_CONTENT = 1,
		DVASPECT_THUMBNAIL = 2,
		DVASPECT_ICON = 4,
		DVASPECT_DOCPRINT = 8
	}

	/// <summary>The direction data goes in.</summary>
	public enum DATADIR
	{
		DATADIR_GET = 1,
		DATADIR_SET = 2
	}

	/// <summary>How an object tells about changes of its data.</summary>
	[Flags]
	public enum ADVF
	{
		ADVF_NODATA = 1,
		ADVF_PRIMEFIRST = 2,
		ADVF_ONLYONCE = 4,
		ADVFCACHE_NOHANDLER = 8,
		ADVFCACHE_FORCEBUILTIN = 16,
		ADVFCACHE_ONSAVE = 32,
		ADVF_DATAONSTOP = 64
	}

	/// <summary>A format of data: the clipboard format, the device, the view, the part and the kind of storage.</summary>
	[StructLayout(LayoutKind.Sequential)]
	public struct FORMATETC
	{
		[MarshalAs(UnmanagedType.U2)]
		public short cfFormat;
		public IntPtr ptd;
		[MarshalAs(UnmanagedType.U4)]
		public DVASPECT dwAspect;
		public int lindex;
		[MarshalAs(UnmanagedType.U4)]
		public TYMED tymed;
	}
}
