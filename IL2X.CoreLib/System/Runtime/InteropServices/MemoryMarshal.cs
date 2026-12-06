using System.Runtime.CompilerServices;
using IL2X.Runtime;

#pragma warning disable CS8500 // pointers to managed types: objects never move, so elements can be addressed like native memory

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// Reinterprets spans and the memory behind them without the checks of the type system.
	///
	/// Deviations from .NET: the methods that need a struct "without references" do not check that (.NET throws
	/// ArgumentException for a type that contains references; here that is the caller's responsibility, because
	/// library code cannot ask the compiler whether a type contains references), and everything around Memory&lt;T&gt;,
	/// ArraySegment&lt;T&gt; and IEnumerable&lt;T&gt; is missing.
	/// </summary>
	public static unsafe partial class MemoryMarshal
	{
		/// <summary>The bytes of the elements.</summary>
		public static Span<byte> AsBytes<T>(Span<T> span) where T : struct
		{
			return new Span<byte>(ref Unsafe.As<T, byte>(ref span._reference), ByteLength(span.Length, sizeof(T)));
		}

		public static ReadOnlySpan<byte> AsBytes<T>(ReadOnlySpan<T> span) where T : struct
		{
			return new ReadOnlySpan<byte>(ref Unsafe.As<T, byte>(ref span._reference), ByteLength(span.Length, sizeof(T)));
		}

		/// <summary>The same memory as elements of another type; bytes at the end that do not make a whole element are left out.</summary>
		public static Span<TTo> Cast<TFrom, TTo>(Span<TFrom> span)
			where TFrom : struct
			where TTo : struct
		{
			return new Span<TTo>(ref Unsafe.As<TFrom, TTo>(ref span._reference), CastLength(span.Length, sizeof(TFrom), sizeof(TTo)));
		}

		public static ReadOnlySpan<TTo> Cast<TFrom, TTo>(ReadOnlySpan<TFrom> span)
			where TFrom : struct
			where TTo : struct
		{
			return new ReadOnlySpan<TTo>(ref Unsafe.As<TFrom, TTo>(ref span._reference), CastLength(span.Length, sizeof(TFrom), sizeof(TTo)));
		}

		/// <summary>A span over memory that starts at a reference. Nothing checks that the memory is that long.</summary>
		public static Span<T> CreateSpan<T>(scoped ref T reference, int length)
		{
			return new Span<T>(ref Unsafe.AsRef(in reference), length);
		}

		public static ReadOnlySpan<T> CreateReadOnlySpan<T>(scoped ref readonly T reference, int length)
		{
			return new ReadOnlySpan<T>(ref Unsafe.AsRef(in reference), length);
		}

		/// <summary>The bytes up to the first zero byte. Null gives an empty span.</summary>
		public static ReadOnlySpan<byte> CreateReadOnlySpanFromNullTerminated(byte* value)
		{
			if (value == null) return default;

			int length = 0;
			while (value[length] != 0) ++length;
			return new ReadOnlySpan<byte>(value, length);
		}

		/// <summary>The characters up to the first zero character. Null gives an empty span.</summary>
		public static ReadOnlySpan<char> CreateReadOnlySpanFromNullTerminated(char* value)
		{
			if (value == null) return default;

			int length = 0;
			while (value[length] != '\0') ++length;
			return new ReadOnlySpan<char>(value, length);
		}

		/// <summary>Reference to the first element without a bounds check; for an empty span it must not be used to read or write.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T GetReference<T>(Span<T> span) => ref span._reference;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T GetReference<T>(ReadOnlySpan<T> span) => ref span._reference;

		/// <summary>
		/// Reference to where the first element is, also of an array without elements; without a bounds check.
		/// Like in .NET, a null array throws NullReferenceException.
		/// </summary>
		public static ref T GetArrayDataReference<T>(T[] array)
		{
			if (array.Length != 0) return ref array[0];
			return ref *(T*)InteropNative.ArrayData(array);
		}

		/// <summary>Reference to the first byte of the elements of any array.</summary>
		public static ref byte GetArrayDataReference(Array array)
		{
			if (array == null) ThrowHelper.ThrowNullReference();
			return ref *(byte*)InteropNative.ArrayData(array!);
		}

		/// <summary>Reads a value from the start of the bytes, which need not be aligned for it.</summary>
		public static T Read<T>(ReadOnlySpan<byte> source) where T : struct
		{
			if (sizeof(T) > source.Length) throw new ArgumentOutOfRangeException("length");
			return Unsafe.ReadUnaligned<T>(ref source._reference);
		}

		public static bool TryRead<T>(ReadOnlySpan<byte> source, out T value) where T : struct
		{
			if (sizeof(T) > source.Length)
			{
				value = default;
				return false;
			}
			value = Unsafe.ReadUnaligned<T>(ref source._reference);
			return true;
		}

		/// <summary>Writes a value to the start of the bytes, which need not be aligned for it.</summary>
		public static void Write<T>(Span<byte> destination, in T value) where T : struct
		{
			if (sizeof(T) > destination.Length) throw new ArgumentOutOfRangeException("length");
			Unsafe.WriteUnaligned(ref destination._reference, value);
		}

		public static bool TryWrite<T>(Span<byte> destination, in T value) where T : struct
		{
			if (sizeof(T) > destination.Length) return false;
			Unsafe.WriteUnaligned(ref destination._reference, value);
			return true;
		}

		/// <summary>The start of the bytes as a value. Deviation from .NET: nothing checks the alignment, like nothing does there.</summary>
		public static ref T AsRef<T>(Span<byte> span) where T : struct
		{
			if (sizeof(T) > span.Length) throw new ArgumentOutOfRangeException("length");
			return ref Unsafe.As<byte, T>(ref span._reference);
		}

		public static ref readonly T AsRef<T>(ReadOnlySpan<byte> span) where T : struct
		{
			if (sizeof(T) > span.Length) throw new ArgumentOutOfRangeException("length");
			return ref Unsafe.As<byte, T>(ref span._reference);
		}

		private static int ByteLength(int length, int elementSize)
		{
			ulong byteLength = (ulong)(uint)length * (ulong)(uint)elementSize;
			if (byteLength > int.MaxValue) ThrowHelper.ThrowOverflow();
			return (int)byteLength;
		}

		private static int CastLength(int length, int fromSize, int toSize)
		{
			if (fromSize == toSize) return length;
			if (fromSize == 1) return (int)((uint)length / (uint)toSize);

			ulong toLength = (ulong)(uint)length * (ulong)(uint)fromSize / (ulong)(uint)toSize;
			if (toLength > int.MaxValue) ThrowHelper.ThrowOverflow();
			return (int)toLength;
		}
	}
}
