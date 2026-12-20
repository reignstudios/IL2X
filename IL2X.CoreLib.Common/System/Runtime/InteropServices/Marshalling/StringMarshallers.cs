using System.Runtime.CompilerServices;
using System.Text;

namespace System.Runtime.InteropServices.Marshalling
{
	// The string marshallers the code of a [LibraryImport] method calls. Their members are those of .NET,
	// since a program that was compiled against .NET names them one by one.

	/// <summary>Strings as zero terminated UTF-16 text (StringMarshalling.Utf16).</summary>
	[CLSCompliant(false)]
	[CustomMarshaller(typeof(string), MarshalMode.Default, typeof(Utf16StringMarshaller))]
	public static unsafe class Utf16StringMarshaller
	{
		/// <summary>A copy of the string in native memory, or null for null. <see cref="Free"/> releases it.</summary>
		public static ushort* ConvertToUnmanaged(string? managed) => (ushort*)Marshal.StringToCoTaskMemUni(managed);

		public static string? ConvertToManaged(ushort* unmanaged) => Marshal.PtrToStringUni((IntPtr)unmanaged);

		public static void Free(ushort* unmanaged) => Marshal.FreeCoTaskMem((IntPtr)unmanaged);

		/// <summary>The first character of the string, to pin it and pass it without a copy; a null reference for null.</summary>
		public static ref readonly char GetPinnableReference(string? str)
		{
			if (str == null) return ref Unsafe.NullRef<char>();
			return ref str.GetPinnableReference();
		}
	}

	/// <summary>Strings as zero terminated UTF-8 text (StringMarshalling.Utf8).</summary>
	[CLSCompliant(false)]
	[CustomMarshaller(typeof(string), MarshalMode.Default, typeof(Utf8StringMarshaller))]
	[CustomMarshaller(typeof(string), MarshalMode.ManagedToUnmanagedIn, typeof(ManagedToUnmanagedIn))]
	public static unsafe class Utf8StringMarshaller
	{
		/// <summary>The string as UTF-8 in native memory, or null for null. <see cref="Free"/> releases it.</summary>
		public static byte* ConvertToUnmanaged(string? managed) => (byte*)Marshal.StringToCoTaskMemUTF8(managed);

		public static string? ConvertToManaged(byte* unmanaged) => Marshal.PtrToStringUTF8((IntPtr)unmanaged);

		public static void Free(byte* unmanaged) => Marshal.FreeCoTaskMem((IntPtr)unmanaged);

		/// <summary>A string as an argument: encoded into a buffer of the caller's stack when it fits there.</summary>
		public ref struct ManagedToUnmanagedIn
		{
			/// <summary>The size of the buffer the caller provides.</summary>
			public static int BufferSize => 0x100;

			private byte* _unmanagedValue;
			private bool _allocated;

			public void FromManaged(string? managed, Span<byte> buffer)
			{
				_unmanagedValue = Utf8Text.Encode(managed, buffer, out _allocated);
			}

			public byte* ToUnmanaged() => _unmanagedValue;

			public void Free()
			{
				if (_allocated) NativeMemory.Free(_unmanagedValue);
			}
		}
	}

	/// <summary>
	/// Strings as zero terminated text in the ANSI code page. As everywhere in IL2X (Marshal.PtrToStringAnsi,
	/// CharSet.Ansi) that is UTF-8 on every system.
	/// </summary>
	[CLSCompliant(false)]
	[CustomMarshaller(typeof(string), MarshalMode.Default, typeof(AnsiStringMarshaller))]
	[CustomMarshaller(typeof(string), MarshalMode.ManagedToUnmanagedIn, typeof(ManagedToUnmanagedIn))]
	public static unsafe class AnsiStringMarshaller
	{
		public static byte* ConvertToUnmanaged(string? managed) => (byte*)Marshal.StringToCoTaskMemAnsi(managed);

		public static string? ConvertToManaged(byte* unmanaged) => Marshal.PtrToStringAnsi((IntPtr)unmanaged);

		public static void Free(byte* unmanaged) => Marshal.FreeCoTaskMem((IntPtr)unmanaged);

		/// <summary>A string as an argument: encoded into a buffer of the caller's stack when it fits there.</summary>
		public ref struct ManagedToUnmanagedIn
		{
			/// <summary>The size of the buffer the caller provides.</summary>
			public static int BufferSize => 0x100;

			private byte* _unmanagedValue;
			private bool _allocated;

			public void FromManaged(string? managed, Span<byte> buffer)
			{
				_unmanagedValue = Utf8Text.Encode(managed, buffer, out _allocated);
			}

			public byte* ToUnmanaged() => _unmanagedValue;

			public void Free()
			{
				if (_allocated) NativeMemory.Free(_unmanagedValue);
			}
		}
	}

	/// <summary>
	/// Strings as BSTR, the strings of COM ([MarshalAs(UnmanagedType.BStr)]): UTF-16 text with its length in
	/// front of it, see <see cref="Marshal.StringToBSTR"/>.
	/// </summary>
	[CLSCompliant(false)]
	[CustomMarshaller(typeof(string), MarshalMode.Default, typeof(BStrStringMarshaller))]
	[CustomMarshaller(typeof(string), MarshalMode.ManagedToUnmanagedIn, typeof(ManagedToUnmanagedIn))]
	public static unsafe class BStrStringMarshaller
	{
		/// <summary>A copy of the string as a BSTR, or null for null. <see cref="Free"/> releases it.</summary>
		public static ushort* ConvertToUnmanaged(string? managed) => (ushort*)Marshal.StringToBSTR(managed);

		public static string? ConvertToManaged(ushort* unmanaged) => unmanaged == null ? null : Marshal.PtrToStringBSTR((IntPtr)unmanaged);

		public static void Free(ushort* unmanaged) => Marshal.FreeBSTR((IntPtr)unmanaged);

		/// <summary>
		/// A string as an argument: laid out as a BSTR in a buffer of the caller's stack when it fits there,
		/// which the native function may read but not keep or release.
		/// </summary>
		public ref struct ManagedToUnmanagedIn
		{
			/// <summary>The size of the buffer the caller provides.</summary>
			public static int BufferSize => 0x100;

			private ushort* _unmanagedValue;
			private bool _allocated;

			public void FromManaged(string? managed, Span<byte> buffer)
			{
				_allocated = false;
				_unmanagedValue = null;
				if (managed == null) return;

				// the length in front of the text and the zero behind it
				int byteCount = managed.Length * sizeof(char);
				if (buffer.Length < sizeof(uint) + byteCount + sizeof(char))
				{
					_unmanagedValue = ConvertToUnmanaged(managed);
					_allocated = true;
					return;
				}

				ushort* text = (ushort*)((byte*)Unsafe.AsPointer(ref MemoryMarshal.GetReference(buffer)) + sizeof(uint));
				*((uint*)text - 1) = (uint)byteCount;
				for (int i = 0; i < managed.Length; i++) text[i] = managed[i];
				text[managed.Length] = 0;
				_unmanagedValue = text;
			}

			public ushort* ToUnmanaged() => _unmanagedValue;

			public void Free()
			{
				if (_allocated) BStrStringMarshaller.Free(_unmanagedValue);
			}
		}
	}

	internal static unsafe class Utf8Text
	{
		/// <summary>
		/// Encodes a string as zero terminated UTF-8 into the buffer, which is pinned memory of the caller, or
		/// into native memory when the buffer is too small (allocated is true then). Null stays null.
		/// </summary>
		internal static byte* Encode(string? managed, Span<byte> buffer, out bool allocated)
		{
			allocated = false;
			if (managed == null) return null;

			fixed (char* chars = &managed.GetRawStringData())
			{
				Encoding utf8 = Encoding.UTF8;
				int byteCount = utf8.GetByteCount(chars, managed.Length);
				byte* bytes = (byte*)Unsafe.AsPointer(ref MemoryMarshal.GetReference(buffer));
				if (byteCount >= buffer.Length)
				{
					bytes = (byte*)NativeMemory.Alloc((nuint)byteCount + 1);
					allocated = true;
				}

				if (byteCount != 0) utf8.GetBytes(chars, managed.Length, bytes, byteCount);
				bytes[byteCount] = 0;
				return bytes;
			}
		}
	}
}
