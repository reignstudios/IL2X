using System.Runtime.CompilerServices;
using System.Text;
using IL2X;
using IL2X.Runtime;

#pragma warning disable CS8500 // pointers to managed types: objects never move, so values can be addressed like native memory

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// Native memory, and the conversion of values and strings between managed and native memory.
	///
	/// HGlobal and CoTaskMem memory come from the allocators .NET uses (il2x_taskmem.c): LocalAlloc and the COM
	/// task allocator on Windows, the C heap everywhere else. Memory of one kind must be released with the
	/// function of the same kind.
	///
	/// Deviations from .NET:
	/// - Structures are converted by code the compiler generates for the type, so the type has to be known
	///   where a structure is read, written or measured: as a type argument, as typeof(X), or as the type of
	///   a value that is boxed for the call. For a type that is only known at run time the bytes are copied
	///   as they are and the size is the managed size, which is right for blittable types only (see
	///   <see cref="SizeOf{T}()"/>).
	/// - "Ansi" text is UTF-8 on every platform, like in .NET on Unix; on Windows .NET uses the code page of
	///   the system. The "Auto" methods of this class use UTF-16 on Windows and UTF-8 everywhere else, like
	///   in .NET. (Text that P/Invoke converts for CharSet.Auto is UTF-16 on every platform, because the
	///   generated code is the same for all of them; see InteropMarshal.)
	/// - The last P/Invoke error is one value of the whole program instead of one per thread.
	/// </summary>
	public static unsafe class Marshal
	{
		/// <summary>The size of a character of the system: 2, a UTF-16 code unit.</summary>
		public static readonly int SystemDefaultCharSize = 2;

		/// <summary>The most bytes one UTF-16 code unit needs as "Ansi" text, which is UTF-8 here: 3.</summary>
		public static readonly int SystemMaxDBCSCharSize = 3;

		// Deviation from .NET: not a value per thread. A threading primitive for thread local data has to exist first.
		private static int s_lastPInvokeError;

		// ---- memory ----

		// The allocators are those of .NET (il2x_taskmem.c), so that a block can be allocated on one side of a
		// native call and released on the other:
		//   HGlobal    LocalAlloc, LocalReAlloc and LocalFree on Windows, the C heap everywhere else
		//   CoTaskMem  CoTaskMemAlloc, CoTaskMemRealloc and CoTaskMemFree on Windows, the C heap everywhere else

		public static IntPtr AllocHGlobal(int cb) => AllocHGlobal((nint)cb);

		/// <summary>Allocates memory that is not initialized. A negative size cannot be allocated: OutOfMemoryException.</summary>
		public static IntPtr AllocHGlobal(IntPtr cb)
		{
			void* result = cb < 0 ? null : InteropNative.LocalAlloc((nuint)cb);
			if (result == null) ThrowHelper.ThrowOutOfMemory();
			return (IntPtr)result;
		}

		/// <summary>
		/// Releases memory of <see cref="AllocHGlobal(nint)"/>, or what native code allocated with LocalAlloc on
		/// Windows. Zero is ignored, and like in .NET every value below 64K on Windows.
		/// </summary>
		public static void FreeHGlobal(IntPtr hglobal) => InteropNative.LocalFree((void*)hglobal);

		/// <summary>Changes the size of a block, which may move. When there is not enough memory the block stays as it is.</summary>
		public static IntPtr ReAllocHGlobal(IntPtr pv, IntPtr cb)
		{
			// LocalReAlloc takes no null block
			if (pv == 0) return AllocHGlobal(cb);

			void* result = cb < 0 ? null : InteropNative.LocalRealloc((void*)pv, (nuint)cb);
			if (result == null) ThrowHelper.ThrowOutOfMemory();
			return (IntPtr)result;
		}

		public static IntPtr AllocCoTaskMem(int cb)
		{
			// like .NET, the size is taken as an unsigned number
			void* result = InteropNative.TaskAlloc((nuint)(uint)cb);
			if (result == null) ThrowHelper.ThrowOutOfMemory();
			return (IntPtr)result;
		}

		/// <summary>
		/// Releases memory of <see cref="AllocCoTaskMem"/>, or what native code allocated with CoTaskMemAlloc on
		/// Windows. Zero is ignored, and like in .NET every value below 64K on Windows.
		/// </summary>
		public static void FreeCoTaskMem(IntPtr ptr) => InteropNative.TaskFree((void*)ptr);

		/// <summary>
		/// Changes the size of a block, which may move; zero is allocated. Like in .NET on Windows a size of 0
		/// releases the block and returns zero there.
		/// </summary>
		public static IntPtr ReAllocCoTaskMem(IntPtr pv, int cb)
		{
			void* result = InteropNative.TaskRealloc((void*)pv, (nuint)(uint)cb);
			if (result == null && cb != 0) ThrowHelper.ThrowOutOfMemory();
			return (IntPtr)result;
		}

		// ---- arrays to native memory ----

		public static void Copy(byte[] source, int startIndex, IntPtr destination, int length) => CopyToNative(source, startIndex, destination, length);
		public static void Copy(char[] source, int startIndex, IntPtr destination, int length) => CopyToNative(source, startIndex, destination, length);
		public static void Copy(short[] source, int startIndex, IntPtr destination, int length) => CopyToNative(source, startIndex, destination, length);
		public static void Copy(int[] source, int startIndex, IntPtr destination, int length) => CopyToNative(source, startIndex, destination, length);
		public static void Copy(long[] source, int startIndex, IntPtr destination, int length) => CopyToNative(source, startIndex, destination, length);
		public static void Copy(float[] source, int startIndex, IntPtr destination, int length) => CopyToNative(source, startIndex, destination, length);
		public static void Copy(double[] source, int startIndex, IntPtr destination, int length) => CopyToNative(source, startIndex, destination, length);
		public static void Copy(IntPtr[] source, int startIndex, IntPtr destination, int length) => CopyToNative(source, startIndex, destination, length);

		private static void CopyToNative<T>(T[] source, int startIndex, IntPtr destination, int length)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (destination == 0) throw new ArgumentNullException("destination");

			// the span checks the range, like in .NET
			new Span<T>(source, startIndex, length).CopyTo(new Span<T>((void*)destination, length));
		}

		// ---- native memory to arrays ----

		public static void Copy(IntPtr source, byte[] destination, int startIndex, int length) => CopyToManaged(source, destination, startIndex, length);
		public static void Copy(IntPtr source, char[] destination, int startIndex, int length) => CopyToManaged(source, destination, startIndex, length);
		public static void Copy(IntPtr source, short[] destination, int startIndex, int length) => CopyToManaged(source, destination, startIndex, length);
		public static void Copy(IntPtr source, int[] destination, int startIndex, int length) => CopyToManaged(source, destination, startIndex, length);
		public static void Copy(IntPtr source, long[] destination, int startIndex, int length) => CopyToManaged(source, destination, startIndex, length);
		public static void Copy(IntPtr source, float[] destination, int startIndex, int length) => CopyToManaged(source, destination, startIndex, length);
		public static void Copy(IntPtr source, double[] destination, int startIndex, int length) => CopyToManaged(source, destination, startIndex, length);
		public static void Copy(IntPtr source, IntPtr[] destination, int startIndex, int length) => CopyToManaged(source, destination, startIndex, length);

		private static void CopyToManaged<T>(IntPtr source, T[] destination, int startIndex, int length)
		{
			if (source == 0) throw new ArgumentNullException("source");
			if (destination == null) throw new ArgumentNullException("destination");
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "StartIndex cannot be less than zero.");
			if (length < 0) throw new ArgumentOutOfRangeException("length", "Non-negative number required.");

			new Span<T>((void*)source, length).CopyTo(new Span<T>(destination, startIndex, length));
		}

		/// <summary>
		/// The address of an element. Objects never move in IL2X, so the array does not have to be pinned; it
		/// has to stay referenced for as long as the address is used. Like in .NET the index is not checked.
		/// </summary>
		public static IntPtr UnsafeAddrOfPinnedArrayElement<T>(T[] arr, int index)
		{
			if (arr == null) throw new ArgumentNullException("arr");
			return (IntPtr)((byte*)InteropNative.ArrayData(arr) + (nuint)(uint)index * (nuint)sizeof(T));
		}

		/// <summary>The address of an element of an array of values without references to objects.</summary>
		public static IntPtr UnsafeAddrOfPinnedArrayElement(Array arr, int index)
		{
			if (arr == null) throw new ArgumentNullException("arr");

			int elementSize = InteropNative.ArrayValueSize(arr);
			if (elementSize == 0) throw new ArgumentException("Object contains references to objects.", "arr");
			return (IntPtr)((byte*)InteropNative.ArrayData(arr) + (nuint)(uint)index * (nuint)elementSize);
		}

		// ---- single values: the address need not be aligned for the value ----

		public static byte ReadByte(IntPtr ptr) => ReadByte(ptr, 0);
		public static byte ReadByte(IntPtr ptr, int ofs) => *Address(ptr, ofs);

		public static short ReadInt16(IntPtr ptr) => ReadInt16(ptr, 0);
		public static short ReadInt16(IntPtr ptr, int ofs) => Unsafe.ReadUnaligned<short>(Address(ptr, ofs));

		public static int ReadInt32(IntPtr ptr) => ReadInt32(ptr, 0);
		public static int ReadInt32(IntPtr ptr, int ofs) => Unsafe.ReadUnaligned<int>(Address(ptr, ofs));

		public static long ReadInt64(IntPtr ptr) => ReadInt64(ptr, 0);
		public static long ReadInt64(IntPtr ptr, int ofs) => Unsafe.ReadUnaligned<long>(Address(ptr, ofs));

		public static IntPtr ReadIntPtr(IntPtr ptr) => ReadIntPtr(ptr, 0);
		public static IntPtr ReadIntPtr(IntPtr ptr, int ofs) => Unsafe.ReadUnaligned<IntPtr>(Address(ptr, ofs));

		public static void WriteByte(IntPtr ptr, byte val) => WriteByte(ptr, 0, val);
		public static void WriteByte(IntPtr ptr, int ofs, byte val) => *Address(ptr, ofs) = val;

		public static void WriteInt16(IntPtr ptr, short val) => WriteInt16(ptr, 0, val);
		public static void WriteInt16(IntPtr ptr, int ofs, short val) => Unsafe.WriteUnaligned(Address(ptr, ofs), val);
		public static void WriteInt16(IntPtr ptr, char val) => WriteInt16(ptr, 0, (short)val);
		public static void WriteInt16(IntPtr ptr, int ofs, char val) => WriteInt16(ptr, ofs, (short)val);

		public static void WriteInt32(IntPtr ptr, int val) => WriteInt32(ptr, 0, val);
		public static void WriteInt32(IntPtr ptr, int ofs, int val) => Unsafe.WriteUnaligned(Address(ptr, ofs), val);

		public static void WriteInt64(IntPtr ptr, long val) => WriteInt64(ptr, 0, val);
		public static void WriteInt64(IntPtr ptr, int ofs, long val) => Unsafe.WriteUnaligned(Address(ptr, ofs), val);

		public static void WriteIntPtr(IntPtr ptr, IntPtr val) => WriteIntPtr(ptr, 0, val);
		public static void WriteIntPtr(IntPtr ptr, int ofs, IntPtr val) => Unsafe.WriteUnaligned(Address(ptr, ofs), val);

		/// <summary>
		/// The address ofs bytes behind ptr. Deviation from .NET: a null pointer is reported as
		/// NullReferenceException; .NET reports the failed access as AccessViolationException.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static byte* Address(IntPtr ptr, int ofs)
		{
			if (ptr == 0) ThrowHelper.ThrowNullReference();
			return (byte*)ptr + ofs;
		}

		// ---- native text to strings ----

		/// <summary>The zero terminated UTF-8 text at the address, or null for a null address.</summary>
		public static string? PtrToStringAnsi(IntPtr ptr) => PtrToStringUTF8(ptr);

		public static string PtrToStringAnsi(IntPtr ptr, int len) => PtrToStringUTF8(ptr, len);

		/// <summary>The zero terminated UTF-16 text at the address, or null for a null address.</summary>
		public static string? PtrToStringUni(IntPtr ptr)
		{
			if (ptr == 0) return null;
			return new string((char*)ptr);
		}

		/// <summary>A string of len UTF-16 code units, which may contain zeroes.</summary>
		public static string PtrToStringUni(IntPtr ptr, int len)
		{
			if (ptr == 0) throw new ArgumentNullException("ptr");
			if (len < 0) throw new ArgumentOutOfRangeException("len", "Non-negative number required.");
			return new string((char*)ptr, 0, len);
		}

		/// <summary>The zero terminated UTF-8 text at the address, or null for a null address. Invalid bytes become U+FFFD.</summary>
		public static string? PtrToStringUTF8(IntPtr ptr)
		{
			if (ptr == 0) return null;

			byte* bytes = (byte*)ptr;
			int length = 0;
			while (bytes[length] != 0) ++length;
			return length == 0 ? string.Empty : Encoding.UTF8.GetString(bytes, length);
		}

		/// <summary>A string decoded from byteLen bytes of UTF-8, which may contain zeroes.</summary>
		public static string PtrToStringUTF8(IntPtr ptr, int byteLen)
		{
			if (ptr == 0) throw new ArgumentNullException("ptr");
			if (byteLen < 0) throw new ArgumentOutOfRangeException("byteLen", "Non-negative number required.");
			return byteLen == 0 ? string.Empty : Encoding.UTF8.GetString((byte*)ptr, byteLen);
		}

		/// <summary>The zero terminated text in the encoding of the platform: UTF-16 on Windows, UTF-8 everywhere else.</summary>
		public static string? PtrToStringAuto(IntPtr ptr) => IsWindows ? PtrToStringUni(ptr) : PtrToStringUTF8(ptr);

		/// <summary>A string of len characters of the platform: UTF-16 code units on Windows, bytes of UTF-8 everywhere else.</summary>
		public static string? PtrToStringAuto(IntPtr ptr, int len) => IsWindows ? PtrToStringUni(ptr, len) : PtrToStringUTF8(ptr, len);

		// ---- strings to native text: zero terminated copies; a null string gives a null address ----

		// The HGlobal copies are released with FreeHGlobal and the CoTaskMem copies with FreeCoTaskMem, by
		// managed or by native code (LocalFree and CoTaskMemFree on Windows).

		public static IntPtr StringToHGlobalAnsi(string? s) => StringToUtf8(s, HGlobal);
		public static IntPtr StringToHGlobalUni(string? s) => StringToUtf16(s, HGlobal);
		public static IntPtr StringToHGlobalAuto(string? s) => IsWindows ? StringToUtf16(s, HGlobal) : StringToUtf8(s, HGlobal);

		public static IntPtr StringToCoTaskMemAnsi(string? s) => StringToUtf8(s, CoTaskMem);
		public static IntPtr StringToCoTaskMemUni(string? s) => StringToUtf16(s, CoTaskMem);
		public static IntPtr StringToCoTaskMemUTF8(string? s) => StringToUtf8(s, CoTaskMem);
		public static IntPtr StringToCoTaskMemAuto(string? s) => IsWindows ? StringToUtf16(s, CoTaskMem) : StringToUtf8(s, CoTaskMem);

		/// <summary>Zeroes the UTF-16 text of <see cref="StringToCoTaskMemUni"/> and releases it.</summary>
		public static void ZeroFreeCoTaskMemUnicode(IntPtr s)
		{
			if (s == 0) return;

			ZeroUtf16(s);
			FreeCoTaskMem(s);
		}

		/// <summary>Zeroes the UTF-8 text of <see cref="StringToCoTaskMemUTF8"/> and releases it.</summary>
		public static void ZeroFreeCoTaskMemUTF8(IntPtr s)
		{
			if (s == 0) return;

			ZeroUtf8(s);
			FreeCoTaskMem(s);
		}

		/// <summary>Zeroes the UTF-16 text of <see cref="StringToHGlobalUni"/> and releases it.</summary>
		public static void ZeroFreeGlobalAllocUnicode(IntPtr s)
		{
			if (s == 0) return;

			ZeroUtf16(s);
			FreeHGlobal(s);
		}

		/// <summary>Zeroes the text of <see cref="StringToHGlobalAnsi"/> and releases it.</summary>
		public static void ZeroFreeGlobalAllocAnsi(IntPtr s)
		{
			if (s == 0) return;

			ZeroUtf8(s);
			FreeHGlobal(s);
		}

		// ---- BSTR: the strings of COM ----

		// A BSTR is UTF-16 text that is followed by a zero and has its length in bytes in the four bytes before
		// it, so it can contain zeroes. On Windows it is allocated and released by oleaut32.dll
		// (SysAllocStringLen, SysFreeString), by managed or by native code; everywhere else it has the same
		// layout in a block of the C heap, like in .NET (il2x_bstr.c).

		/// <summary>A copy of the string as a BSTR, or zero for null. <see cref="FreeBSTR"/> releases it.</summary>
		public static IntPtr StringToBSTR(string? s)
		{
			if (s == null) return 0;

			char* result = (char*)InteropNative.BstrAlloc((nuint)s.Length);
			if (result == null) ThrowHelper.ThrowOutOfMemory();
			fixed (char* chars = &s.GetRawStringData())
			{
				RuntimeNative.MemoryCopy(result, chars, (nuint)s.Length * sizeof(char));
			}
			return (IntPtr)result;
		}

		/// <summary>The text of a BSTR, in its whole length.</summary>
		public static string PtrToStringBSTR(IntPtr ptr)
		{
			if (ptr == 0) throw new ArgumentNullException("ptr");
			return new string((char*)ptr, 0, (int)(BstrByteLength(ptr) / sizeof(char)));
		}

		/// <summary>Releases a BSTR of <see cref="StringToBSTR"/> or of native code. Zero is ignored.</summary>
		public static void FreeBSTR(IntPtr ptr) => InteropNative.BstrFree((void*)ptr);

		/// <summary>Zeroes the text of a BSTR and releases it.</summary>
		public static void ZeroFreeBSTR(IntPtr s)
		{
			if (s == 0) return;

			InteropNative.MemorySet((void*)s, 0, BstrByteLength(s));
			FreeBSTR(s);
		}

		private static uint BstrByteLength(IntPtr text) => *((uint*)text - 1);

		private static void ZeroUtf16(IntPtr s)
		{
			char* chars = (char*)s;
			while (*chars != '\0') *chars++ = '\0';
		}

		private static void ZeroUtf8(IntPtr s)
		{
			byte* bytes = (byte*)s;
			while (*bytes != 0) *bytes++ = 0;
		}

		private static bool IsWindows => InteropNative.OSPlatform() == OSInfoPlatform.Windows;

		// ---- where the native copy of a string lies, which is what releases it ----

		/// <summary>The C heap (InteropNative.Free): copies that only live for the time of a native call.</summary>
		internal const int CHeap = 0;

		/// <summary>FreeHGlobal releases it.</summary>
		internal const int HGlobal = 1;

		/// <summary>FreeCoTaskMem releases it.</summary>
		internal const int CoTaskMem = 2;

		private static void* AllocateText(nuint byteCount, int memory)
		{
			void* result = memory == HGlobal ? InteropNative.LocalAlloc(byteCount)
				: memory == CoTaskMem ? InteropNative.TaskAlloc(byteCount)
				: InteropNative.Alloc(byteCount);
			if (result == null) ThrowHelper.ThrowOutOfMemory();
			return result;
		}

		internal static IntPtr StringToUtf8(string? s, int memory)
		{
			if (s == null) return 0;

			fixed (char* chars = &s.GetRawStringData())
			{
				Encoding utf8 = Encoding.UTF8;
				int byteCount = utf8.GetByteCount(chars, s.Length);
				byte* bytes = (byte*)AllocateText((nuint)byteCount + 1, memory);

				if (byteCount != 0) utf8.GetBytes(chars, s.Length, bytes, byteCount);
				bytes[byteCount] = 0;
				return (IntPtr)bytes;
			}
		}

		internal static IntPtr StringToUtf16(string? s, int memory)
		{
			if (s == null) return 0;

			nuint byteCount = ((nuint)s.Length + 1) * sizeof(char);
			char* result = (char*)AllocateText(byteCount, memory);

			// a string is always followed by a terminating zero, which is copied along
			fixed (char* chars = &s.GetRawStringData())
			{
				RuntimeNative.MemoryCopy(result, chars, byteCount);
			}
			return (IntPtr)result;
		}

		// ---- structures ----

		// The compiler replaces calls of the members below when the type has another layout in native code
		// than in managed code: structures with bool, text or delegate fields and classes with a layout get a
		// native structure and the code that copies field by field (InteropStubGenerator of IL2X.Core), the
		// same that is used when such a value is passed to a P/Invoke method. The bodies here are what runs
		// for every other type and for types the compiler does not know at the call.

		// An enum is not a structure: like .NET, the four methods refuse an enum type with ArgumentException.
		// Where the compiler knows the type at the call (a type argument, typeof(E), a value that is boxed
		// for the call) it calls one of the Enum... methods below instead, and for a type that is no enum the
		// method that does the work without a test. What is left are the calls with a Type or an object the
		// compiler knows nothing about: the public methods, which test one flag of the description of the type.

		// SizeOf<T>(T) and StructureToPtr<T> work on the type of the object like in .NET, not on T: with
		// T = System.Enum, System.ValueType, an interface or object the value is a boxed structure of another
		// type. The compiler calls the member that takes an object for such a T, so the bodies of the generic
		// members only run for a T that is the type of the value.

		private const string NoLayout = "The specified structure must be blittable or have layout information.";

		private static bool IsEnum(void* type) => (ReflectionNative.TypeFlags(type) & ReflectionNative.FlagEnum) != 0;

		private static ArgumentException NotMarshalable(void* type)
		{
			return new ArgumentException("Type '" + String.CreateFromUtf8(ReflectionNative.TypeName(type)) + "' cannot be marshaled as an unmanaged structure; no meaningful size or offset can be computed.");
		}

		/// <summary>Marshal.SizeOf of an enum E that is known at the call.</summary>
		internal static int EnumSizeOf<T>() => throw NotMarshalable(typeof(T)._handle);

		/// <summary>Marshal.StructureToPtr of a value of an enum type that is known at the call. Like .NET, the address is looked at first.</summary>
		internal static void EnumStructureToPtr(IntPtr ptr)
		{
			if (ptr == 0) throw new ArgumentNullException("ptr");
			throw new ArgumentException(NoLayout, "structure");
		}

		/// <summary>Marshal.DestroyStructure of an enum type that is known at the call. Like .NET, the address is looked at first.</summary>
		internal static void EnumDestroyStructure(IntPtr ptr)
		{
			if (ptr == 0) throw new ArgumentNullException("ptr");
			throw new ArgumentException(NoLayout, "structuretype");
		}

		/// <summary>
		/// The size of a value in native memory, in bytes.
		/// Deviation from .NET: for a type that is only known at run time (a System.Type that is not typeof(X)
		/// at the call) this is the managed size, which is the native size for blittable types only.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalSizeOf)]
		public static int SizeOf<T>() => Unsafe.SizeOf<T>();

		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalSizeOf)]
		public static int SizeOf<T>(T structure)
		{
			if (structure == null) throw new ArgumentNullException("structure");
			return Unsafe.SizeOf<T>();
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalSizeOf)]
		public static int SizeOf(Type t)
		{
			if (t != null && IsEnum(t._handle)) throw NotMarshalable(t._handle);
			return SizeOfType(t!);
		}

		/// <summary>SizeOf(Type) without the test for enums: the compiler calls this where the type is typeof(X) and X is no enum.</summary>
		internal static int SizeOfType(Type t)
		{
			if (t == null) throw new ArgumentNullException("t");

			int size = ReflectionNative.TypeValueSize(t._handle);
			if (size == 0) throw NotMarshalable(t._handle);
			return size;
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalSizeOf)]
		public static int SizeOf(object structure)
		{
			if (structure != null)
			{
				void* type = RuntimeNative.ObjectType(structure);
				if (IsEnum(type)) throw NotMarshalable(type);
			}
			return SizeOfObject(structure!);
		}

		/// <summary>SizeOf(object) without the test for enums: the compiler calls this where it sees the value being boxed for the call and it is no enum.</summary>
		internal static int SizeOfObject(object structure)
		{
			if (structure == null) throw new ArgumentNullException("structure");

			void* type = RuntimeNative.ObjectType(structure);
			int size = ReflectionNative.TypeValueSize(type);
			if (size == 0) throw NotMarshalable(type);
			return size;
		}

		/// <summary>
		/// Reads a structure from native memory.
		/// Deviation from .NET: for a type the compiler does not convert (see above) the bytes are copied as
		/// they are, which is what .NET does for blittable types; classes without a layout throw
		/// NotSupportedException.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalPtrToStructure)]
		public static T? PtrToStructure<T>(IntPtr ptr)
		{
			if (default(T) == null)
			{
				// like .NET: a null address gives null for a reference type
				if (ptr == 0) return default;
				throw new NotSupportedException("Marshalling to classes is not supported.");
			}

			if (ptr == 0) ThrowHelper.ThrowNullReference();
			return Unsafe.ReadUnaligned<T>((void*)ptr);
		}

		/// <summary>
		/// PtrToStructure(ptr, typeof(T)) for a structure that is copied as it is: the compiler calls this
		/// instead, so the value is boxed by code it sees and the object is a T like any other.
		/// </summary>
		internal static object? PtrToStructureBoxed<T>(IntPtr ptr) where T : struct
		{
			if (ptr == 0) return null;
			return Unsafe.ReadUnaligned<T>((void*)ptr);
		}

		/// <summary>
		/// PtrToStructure&lt;E&gt;(ptr) of an enum E, which .NET refuses: an enum is not a structure with a layout.
		/// The compiler calls this instead where the type argument is an enum, so nothing is tested at run time.
		/// </summary>
		internal static T EnumPtrToStructure<T>(IntPtr ptr)
		{
			// like .NET, which looks at the address first
			if (ptr == 0) ThrowHelper.ThrowNullReference();
			throw new ArgumentException(NoLayout, "structure");
		}

		/// <summary>The same for PtrToStructure(ptr, typeof(E)), where a null address gives null.</summary>
		internal static object? EnumPtrToStructureBoxed(IntPtr ptr)
		{
			if (ptr == 0) return null;
			throw new ArgumentException(NoLayout, "structure");
		}

		/// <summary>
		/// Reads a structure of a type given as an object and returns it boxed; a null address gives null.
		/// Deviation from .NET: when the type is not typeof(X) at the call the bytes are copied as they are.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalPtrToStructure)]
		public static object? PtrToStructure(IntPtr ptr, Type structureType)
		{
			// like .NET: the address, then the type, then what the type is
			if (ptr != 0 && structureType != null && IsEnum(structureType._handle)) throw new ArgumentException(NoLayout, "structure");
			return PtrToStructureOfType(ptr, structureType!);
		}

		/// <summary>PtrToStructure(IntPtr, Type) without the test for enums: the compiler calls this where the type is typeof(X) and X is no enum.</summary>
		internal static object? PtrToStructureOfType(IntPtr ptr, Type structureType)
		{
			if (ptr == 0) return null;
			if (structureType == null) throw new ArgumentNullException("structureType");

			int size = ReflectionNative.TypeValueSize(structureType._handle);
			if (size == 0) throw new NotSupportedException("Marshalling to '" + structureType.FullName + "' is only supported where the type is known when the program is compiled (typeof(X)).");
			return ReflectionNative.BoxBytes(structureType._handle, (void*)ptr, size);
		}

		/// <summary>
		/// Writes a structure to native memory.
		/// Deviation from .NET: for a type the compiler does not convert the bytes are copied as they are, see
		/// <see cref="PtrToStructure{T}(nint)"/>. fDeleteOld has no effect: what the old content owns (text) is
		/// not released; use <see cref="DestroyStructure{T}(nint)"/> before writing.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalStructureToPtr)]
		public static void StructureToPtr<T>([System.Diagnostics.CodeAnalysis.NotNull] T structure, IntPtr ptr, bool fDeleteOld)
		{
			if (ptr == 0) throw new ArgumentNullException("ptr");
			if (structure == null) throw new ArgumentNullException("structure");
			if (default(T) == null) throw new NotSupportedException("Marshalling of classes is not supported.");

			Unsafe.WriteUnaligned((void*)ptr, structure);
		}

		/// <summary>
		/// Writes a boxed structure to native memory.
		/// Deviation from .NET: when the compiler does not see the value being boxed for the call, the bytes
		/// are copied as they are.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalStructureToPtr)]
		public static void StructureToPtr(object structure, IntPtr ptr, bool fDeleteOld)
		{
			// like .NET: the address, then the object, then what its type is
			if (ptr != 0 && structure != null && IsEnum(RuntimeNative.ObjectType(structure))) throw new ArgumentException(NoLayout, "structure");
			StructureToPtrOfObject(structure!, ptr, fDeleteOld);
		}

		/// <summary>StructureToPtr(object, IntPtr, bool) without the test for enums: the compiler calls this where it sees the value being boxed for the call and it is no enum.</summary>
		internal static void StructureToPtrOfObject(object structure, IntPtr ptr, bool fDeleteOld)
		{
			if (ptr == 0) throw new ArgumentNullException("ptr");
			if (structure == null) throw new ArgumentNullException("structure");

			void* value = ReflectionNative.BoxedValue(structure);
			int size = ReflectionNative.TypeValueSize(RuntimeNative.ObjectType(structure));
			if (value == null || size == 0) throw new NotSupportedException("Marshalling of classes is only supported where the type is known when the program is compiled.");
			RuntimeNative.MemoryCopy((void*)ptr, value, (nuint)size);
		}

		/// <summary>
		/// Releases what a structure in native memory owns: the copies of its text, which are CoTaskMem memory
		/// like in .NET. Does nothing for types that are copied as they are.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalDestroyStructure)]
		public static void DestroyStructure<T>(IntPtr ptr)
		{
			if (ptr == 0) throw new ArgumentNullException("ptr");
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalDestroyStructure)]
		public static void DestroyStructure(IntPtr ptr, Type structuretype)
		{
			// like .NET: the address, then the type, then what the type is
			if (ptr != 0 && structuretype != null && IsEnum(structuretype._handle)) throw new ArgumentException(NoLayout, "structuretype");
			DestroyStructureOfType(ptr, structuretype!);
		}

		/// <summary>DestroyStructure(IntPtr, Type) without the test for enums: the compiler calls this where the type is typeof(X) and X is no enum.</summary>
		internal static void DestroyStructureOfType(IntPtr ptr, Type structuretype)
		{
			if (ptr == 0) throw new ArgumentNullException("ptr");
			if (structuretype == null) throw new ArgumentNullException("structuretype");
		}

		// ---- the error of the last native call ----

		/// <summary>
		/// The error stored with <see cref="SetLastPInvokeError"/>.
		/// Deviation from .NET: one value for the whole program, not one per thread, and it is not thread safe.
		/// </summary>
		public static int GetLastPInvokeError() => s_lastPInvokeError;

		public static void SetLastPInvokeError(int error) => s_lastPInvokeError = error;

		/// <summary>The same value as <see cref="GetLastPInvokeError"/>.</summary>
		public static int GetLastWin32Error() => s_lastPInvokeError;

		/// <summary>The last error as an HRESULT: unchanged when it is one already, otherwise as a Win32 error (0x8007xxxx).</summary>
		public static int GetHRForLastWin32Error()
		{
			int error = s_lastPInvokeError;
			if ((error & unchecked((int)0x80000000)) == unchecked((int)0x80000000)) return error;
			return (error & 0x0000FFFF) | unchecked((int)0x80070000);
		}

		/// <summary>
		/// The error code of the last call into the operating system made by this thread: GetLastError() on
		/// Windows, errno everywhere else.
		/// </summary>
		public static int GetLastSystemError() => InteropMarshal.GetLastSystemError();

		public static void SetLastSystemError(int error) => InteropMarshal.SetLastSystemError(error);

		/// <summary>Gives a SafeHandle object the handle native code returned (what the code of a [LibraryImport] method calls).</summary>
		public static void InitHandle(SafeHandle safeHandle, IntPtr handle) => safeHandle.InitHandle(handle);

		// ---- delegates and native function pointers ----

		/// <summary>
		/// A native function pointer that calls the delegate.
		///
		/// Deviations from .NET (see <see cref="InteropMarshal.RegisterCallback"/>): the code that converts the
		/// arguments is generated by the compiler for the type argument, the pointer stays valid for the rest of
		/// the program and keeps the delegate alive, and the number of different delegates of one type that can
		/// be converted is limited.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalGetFunctionPointerForDelegate)]
		public static extern IntPtr GetFunctionPointerForDelegate<TDelegate>(TDelegate d) where TDelegate : notnull;

		/// <summary>
		/// Deviation from .NET: only supported where the compiler knows the type of the delegate, which is when
		/// the argument is a value of a delegate type (not of System.Delegate or object).
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalGetFunctionPointerForDelegate)]
		public static extern IntPtr GetFunctionPointerForDelegate(Delegate d);

		/// <summary>
		/// A delegate that calls a native function. The code that converts the arguments is generated by the
		/// compiler for the type argument. Deviation from .NET: every call returns a new delegate.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalGetDelegateForFunctionPointer)]
		public static extern TDelegate GetDelegateForFunctionPointer<TDelegate>(IntPtr ptr);

		/// <summary>
		/// A delegate of the given type that calls a native function.
		/// Deviation from .NET: the code that converts the arguments is generated when the program is compiled.
		/// Where the argument is typeof(X) the compiler uses the code of X directly. Otherwise the type is
		/// looked up when the program runs, among the delegate types that appear as typeof(X) somewhere in the
		/// program; for any other type (one that only exists as the type of an object, or whose signature cannot
		/// be converted) this throws NotSupportedException.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.MarshalGetDelegateForFunctionPointer)]
		public static Delegate GetDelegateForFunctionPointer(IntPtr ptr, Type t)
		{
			if (ptr == 0) throw new ArgumentNullException("ptr");
			if (t == null) throw new ArgumentNullException("t");

			void* factory = ReflectionNative.DelegateFactory(t._handle);
			if (factory == null)
			{
				if (!typeof(Delegate).IsAssignableFrom(t) || t == typeof(Delegate) || t == typeof(MulticastDelegate))
				{
					throw new ArgumentException("Type must derive from Delegate.", "t");
				}
				throw new NotSupportedException("Marshal.GetDelegateForFunctionPointer: '" + t.FullName
					+ "' is not a delegate type the program names with typeof, or its signature cannot be converted for native code.");
			}
			return ((delegate*<IntPtr, Delegate>)factory)(ptr);
		}

		// ---- COM: the three functions every interface starts with ----
		// A COM interface pointer is the address of a pointer to a table of functions; the first three are
		// QueryInterface, AddRef and Release of IUnknown.

		/// <summary>IUnknown::AddRef. Returns the new reference count.</summary>
		public static int AddRef(IntPtr pUnk)
		{
			if (pUnk == 0) throw new ArgumentNullException("pUnk");
			return (int)((delegate* unmanaged[Stdcall]<IntPtr, uint>)(*(void***)pUnk)[1])(pUnk);
		}

		/// <summary>IUnknown::Release. Returns the new reference count.</summary>
		public static int Release(IntPtr pUnk)
		{
			if (pUnk == 0) throw new ArgumentNullException("pUnk");
			return (int)((delegate* unmanaged[Stdcall]<IntPtr, uint>)(*(void***)pUnk)[2])(pUnk);
		}

		/// <summary>IUnknown::QueryInterface. Returns the HRESULT.</summary>
		public static int QueryInterface(IntPtr pUnk, in Guid iid, out IntPtr ppv)
		{
			if (pUnk == 0) throw new ArgumentNullException("pUnk");
			fixed (Guid* id = &iid)
			fixed (IntPtr* result = &ppv)
			{
				return ((delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int>)(*(void***)pUnk)[0])(pUnk, id, result);
			}
		}

		// ---- built-in COM ----
		// The COM support inside the .NET runtime on Windows, which makes COM objects of managed objects and
		// managed objects of COM objects by itself. IL2X does not have it; COM goes through ComWrappers. The
		// methods are there and behave as in .NET on a system without built-in COM: nothing is a COM object of
		// that kind, and what would need one throws PlatformNotSupportedException.

		private static PlatformNotSupportedException NoBuiltInCom() => new PlatformNotSupportedException("COM Interop is not supported on this platform.");

		public static bool AreComObjectsAvailableForCleanup() => false;

		public static void CleanupUnusedObjectsInCurrentContext()
		{
		}

		public static bool IsComObject(object o)
		{
			if (o == null) throw new ArgumentNullException(nameof(o));
			return false;
		}

		public static bool IsTypeVisibleFromCom(Type t)
		{
			if (t == null) throw new ArgumentNullException(nameof(t));
			return false;
		}

		public static int ReleaseComObject(object o)
		{
			// what .NET throws for null on Windows
			if (o == null) throw new NullReferenceException();
			throw NoBuiltInCom();
		}

		public static int FinalReleaseComObject(object o)
		{
			if (o == null) throw new ArgumentNullException(nameof(o));
			throw NoBuiltInCom();
		}

		public static object? GetComObjectData(object obj, object key)
		{
			if (obj == null) throw new ArgumentNullException(nameof(obj));
			if (key == null) throw new ArgumentNullException(nameof(key));
			throw NoBuiltInCom();
		}

		public static bool SetComObjectData(object obj, object key, object? data)
		{
			if (obj == null) throw new ArgumentNullException(nameof(obj));
			if (key == null) throw new ArgumentNullException(nameof(key));
			throw NoBuiltInCom();
		}

		public static IntPtr GetIUnknownForObject(object o)
		{
			if (o == null) throw new ArgumentNullException(nameof(o));
			throw NoBuiltInCom();
		}

		public static IntPtr GetIDispatchForObject(object o)
		{
			if (o == null) throw new ArgumentNullException(nameof(o));
			throw NoBuiltInCom();
		}

		public static IntPtr GetComInterfaceForObject(object o, Type T)
		{
			if (o == null) throw new ArgumentNullException(nameof(o));
			if (T == null) throw new ArgumentNullException(nameof(T));
			throw NoBuiltInCom();
		}

		public static IntPtr GetComInterfaceForObject(object o, Type T, CustomQueryInterfaceMode mode)
		{
			if (o == null) throw new ArgumentNullException(nameof(o));
			if (T == null) throw new ArgumentNullException(nameof(T));
			throw NoBuiltInCom();
		}

		public static IntPtr GetComInterfaceForObject<T, TInterface>(T o) => throw NoBuiltInCom();

		public static object GetObjectForIUnknown(IntPtr pUnk)
		{
			if (pUnk == 0) throw new ArgumentNullException(nameof(pUnk));
			throw NoBuiltInCom();
		}

		public static object GetUniqueObjectForIUnknown(IntPtr unknown) => throw NoBuiltInCom();

		public static object GetTypedObjectForIUnknown(IntPtr pUnk, Type t) => throw NoBuiltInCom();

		public static IntPtr CreateAggregatedObject(IntPtr pOuter, object o) => throw NoBuiltInCom();

		public static IntPtr CreateAggregatedObject<T>(IntPtr pOuter, T o) where T : notnull => throw NoBuiltInCom();

		public static object? CreateWrapperOfType(object? o, Type t) => throw NoBuiltInCom();

		public static TWrapper CreateWrapperOfType<T, TWrapper>(T? o) => throw NoBuiltInCom();

		public static void ChangeWrapperHandleStrength(object otp, bool fIsWeak) => throw NoBuiltInCom();

		public static object BindToMoniker(string monikerName) => throw NoBuiltInCom();

		public static int GetStartComSlot(Type t) => throw NoBuiltInCom();

		public static int GetEndComSlot(Type t) => throw NoBuiltInCom();

		public static void GetNativeVariantForObject(object? obj, IntPtr pDstNativeVariant)
		{
			if (pDstNativeVariant == 0) throw new ArgumentNullException(nameof(pDstNativeVariant));
			throw NoBuiltInCom();
		}

		public static void GetNativeVariantForObject<T>(T? obj, IntPtr pDstNativeVariant)
		{
			if (pDstNativeVariant == 0) throw new ArgumentNullException(nameof(pDstNativeVariant));
			throw NoBuiltInCom();
		}

		public static object? GetObjectForNativeVariant(IntPtr pSrcNativeVariant)
		{
			if (pSrcNativeVariant == 0) throw new ArgumentNullException(nameof(pSrcNativeVariant));
			throw NoBuiltInCom();
		}

		public static T? GetObjectForNativeVariant<T>(IntPtr pSrcNativeVariant)
		{
			if (pSrcNativeVariant == 0) throw new ArgumentNullException(nameof(pSrcNativeVariant));
			throw NoBuiltInCom();
		}

		public static object?[] GetObjectsForNativeVariants(IntPtr aSrcNativeVariant, int cVars)
		{
			if (aSrcNativeVariant == 0) throw new ArgumentNullException(nameof(aSrcNativeVariant));
			throw NoBuiltInCom();
		}

		public static T[] GetObjectsForNativeVariants<T>(IntPtr aSrcNativeVariant, int cVars)
		{
			if (aSrcNativeVariant == 0) throw new ArgumentNullException(nameof(aSrcNativeVariant));
			throw NoBuiltInCom();
		}

		// ---- HRESULTs ----

		/// <summary>
		/// The exception that stands for a failure code of native code; null for a code of success.
		/// Deviation from .NET: the codes the core library has an exception for give that exception, all others
		/// a <see cref="COMException"/>; the message is the one of the exception type, not a text of the
		/// system, and there is no error information of COM (IErrorInfo).
		/// </summary>
		public static Exception? GetExceptionForHR(int errorCode)
		{
			if (errorCode >= 0) return null;

			Exception exception;
			switch ((uint)errorCode)
			{
				case 0x8007000E: exception = new OutOfMemoryException(); break; // E_OUTOFMEMORY
				case 0x80070057: exception = new ArgumentException(); break; // E_INVALIDARG
				case 0x80004001: exception = new NotImplementedException(); break; // E_NOTIMPL
				case 0x80004002: exception = new InvalidCastException(); break; // E_NOINTERFACE
				case 0x80004003: exception = new NullReferenceException(); break; // E_POINTER
				case 0x80070005: exception = new UnauthorizedAccessException(); break; // E_ACCESSDENIED
				case 0x80070002: exception = new System.IO.FileNotFoundException(); break;
				case 0x80070003: exception = new System.IO.DirectoryNotFoundException(); break;
				case 0x80020012: exception = new DivideByZeroException(); break; // DISP_E_DIVBYZERO
				case 0x80131502: exception = new ArgumentOutOfRangeException(); break;
				case 0x80131508: exception = new IndexOutOfRangeException(); break;
				case 0x80131509: exception = new InvalidOperationException(); break;
				case 0x80131515: exception = new NotSupportedException(); break;
				case 0x80131516: exception = new OverflowException(); break;
				case 0x80131537: exception = new FormatException(); break;
				case 0x80131539: exception = new PlatformNotSupportedException(); break;
				case 0x8013153B: exception = new OperationCanceledException(); break;
				case 0x80131620: exception = new System.IO.IOException(); break;
				case 0x80131622: exception = new ObjectDisposedException(null); break;
				default: exception = new COMException("Exception from HRESULT: 0x" + InteropFormat.Hex8(errorCode), errorCode); break;
			}
			exception.HResult = errorCode;
			return exception;
		}

		public static Exception? GetExceptionForHR(int errorCode, IntPtr errorInfo) => GetExceptionForHR(errorCode);

		/// <summary>
		/// The exception for a failure code that a method of a COM interface returned; iid and pUnk name the
		/// interface and the object. Deviation from .NET, which asks the object for its error information
		/// (ISupportErrorInfo, IErrorInfo): they are not looked at, see <see cref="GetExceptionForHR(int)"/>.
		/// </summary>
		public static Exception? GetExceptionForHR(int errorCode, in Guid iid, IntPtr pUnk) => GetExceptionForHR(errorCode);

		/// <summary>Throws the exception of a failure code, see <see cref="GetExceptionForHR(int)"/>; does nothing for a code of success.</summary>
		public static void ThrowExceptionForHR(int errorCode)
		{
			if (errorCode < 0) throw GetExceptionForHR(errorCode)!;
		}

		public static void ThrowExceptionForHR(int errorCode, IntPtr errorInfo) => ThrowExceptionForHR(errorCode);

		/// <summary>Throws the exception of <see cref="GetExceptionForHR(int, in Guid, IntPtr)"/>; does nothing for a code of success.</summary>
		public static void ThrowExceptionForHR(int errorCode, in Guid iid, IntPtr pUnk) => ThrowExceptionForHR(errorCode);

		/// <summary>The HRESULT of an exception; 0 for none.</summary>
		public static int GetHRForException(Exception? e) => e == null ? 0 : e.HResult;

		#region Not implemented
		// These members of .NET need more than the compiler provides so far:
		//
		//   OffsetOf(Type, string), OffsetOf<T>(string): need the names of fields
		//   PtrToStructure(IntPtr, object), PtrToStructure<T>(IntPtr, T): copy into an existing object
		#endregion
	}
}
