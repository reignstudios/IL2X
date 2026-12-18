#pragma warning disable CS8500 // pointers to managed types: objects never move, so references can be treated like native pointers

using IL2X;

namespace System.Runtime.CompilerServices
{
	/// <summary>
	/// Operations on references that bypass the type system.
	///
	/// Deviation from .NET: the members are written in C# instead of IL: objects never move in IL2X, so a
	/// reference can be turned into a pointer and back.
	/// </summary>
	public static unsafe class Unsafe
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int SizeOf<T>() => sizeof(T);

		/// <summary>The reference elementOffset elements behind (or in front of) the given one.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T Add<T>(ref T source, int elementOffset)
		{
			fixed (T* pointer = &source) return ref pointer[elementOffset];
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T Subtract<T>(ref T source, int elementOffset)
		{
			fixed (T* pointer = &source) return ref *(pointer - elementOffset);
		}

		/// <summary>The address of what the reference refers to; the reference may be a read only one, as in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void* AsPointer<T>(ref readonly T value)
		{
			fixed (T* pointer = &value) return pointer;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T AsRef<T>(void* source) => ref *(T*)source;

		/// <summary>Turns a read only reference into a writable one.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T AsRef<T>(scoped ref readonly T source)
		{
			fixed (T* pointer = &source) return ref *pointer;
		}

		/// <summary>Reinterprets a reference as a reference to another type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref TTo As<TFrom, TTo>(ref TFrom source)
		{
			fixed (TFrom* pointer = &source) return ref *(TTo*)pointer;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AreSame<T>(ref readonly T left, ref readonly T right)
		{
			fixed (T* leftPointer = &left)
			fixed (T* rightPointer = &right)
			{
				return leftPointer == rightPointer;
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T NullRef<T>() => ref *(T*)null;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsNullRef<T>(ref readonly T source)
		{
			fixed (T* pointer = &source) return pointer == null;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T Read<T>(void* source) => *(T*)source;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Write<T>(void* destination, T value) => *(T*)destination = value;

		// Unaligned access: the bytes of the value are copied with memcpy, which has no alignment requirements.
		// Reading or writing through a pointer of the value's type would tell the C compiler that the address is
		// aligned for that type, and it may rely on it: asm.js for one reads a float at the address rounded down
		// to a multiple of 4. The compilers turn a memcpy of a fixed small size into the plain loads and stores
		// of the CPU where those work for any address, so there is no call.

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T ReadUnaligned<T>(void* source)
		{
			T value;
			CopyValue(&value, source, (nuint)sizeof(T));
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T ReadUnaligned<T>(scoped ref readonly byte source)
		{
			T value;
			fixed (byte* pointer = &source) CopyValue(&value, pointer, (nuint)sizeof(T));
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void WriteUnaligned<T>(void* destination, T value) => CopyValue(destination, &value, (nuint)sizeof(T));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void WriteUnaligned<T>(ref byte destination, T value)
		{
			fixed (byte* pointer = &destination) CopyValue(pointer, &value, (nuint)sizeof(T));
		}

		/// <summary>Copies the bytes of a value to or from a variable of its own: the two never overlap.</summary>
		[IL2X.NativeExtern(IL2X.NativeTarget.C, "memcpy", Header = "<string.h>")]
		private static extern void* CopyValue(void* destination, void* source, nuint byteCount);

		/// <summary>
		/// Leaves the value as it is: tells the C# compiler it is assigned.
		/// Deviation from .NET: a local variable passed directly is zeroed when its method starts, also where
		/// the method opted out of that with [SkipLocalsInit]. Code using this method reads such variables on
		/// purpose (for example to blend the unset parts away), and reading a variable that was never written
		/// is undefined behaviour in C, however the value is used.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		[RuntimeIntrinsic(RuntimeIntrinsics.UnsafeSkipInit)]
		public static void SkipInit<T>(out T value)
		{
			fixed (T* pointer = &value) { }
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T Add<T>(ref T source, nuint elementOffset)
		{
			fixed (T* pointer = &source) return ref pointer[elementOffset];
		}

		/// <summary>Reinterprets a value as a value of another type of the same size.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static TTo BitCast<TFrom, TTo>(TFrom source)
			where TFrom : struct
			where TTo : struct
		{
			if (sizeof(TFrom) != sizeof(TTo)) IL2X.Runtime.ThrowHelper.ThrowNotSupported();
			return *(TTo*)&source;
		}

		// ---- element offsets ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T Add<T>(ref T source, nint elementOffset)
		{
			fixed (T* pointer = &source) return ref pointer[elementOffset];
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void* Add<T>(void* source, int elementOffset) => (byte*)source + (nint)elementOffset * (nint)sizeof(T);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T Subtract<T>(ref T source, nint elementOffset)
		{
			fixed (T* pointer = &source) return ref *(pointer - elementOffset);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T Subtract<T>(ref T source, nuint elementOffset)
		{
			fixed (T* pointer = &source) return ref *(pointer - elementOffset);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void* Subtract<T>(void* source, int elementOffset) => (byte*)source - (nint)elementOffset * (nint)sizeof(T);

		// ---- byte offsets ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T AddByteOffset<T>(ref T source, nint byteOffset)
		{
			fixed (T* pointer = &source) return ref *(T*)((byte*)pointer + byteOffset);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T AddByteOffset<T>(ref T source, nuint byteOffset)
		{
			fixed (T* pointer = &source) return ref *(T*)((byte*)pointer + byteOffset);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T SubtractByteOffset<T>(ref T source, nint byteOffset)
		{
			fixed (T* pointer = &source) return ref *(T*)((byte*)pointer - byteOffset);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref T SubtractByteOffset<T>(ref T source, nuint byteOffset)
		{
			fixed (T* pointer = &source) return ref *(T*)((byte*)pointer - byteOffset);
		}

		/// <summary>The number of bytes from origin to target; negative when target comes first.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static nint ByteOffset<T>(ref readonly T origin, ref readonly T target)
		{
			fixed (T* originPointer = &origin)
			fixed (T* targetPointer = &target)
			{
				return (nint)((byte*)targetPointer - (byte*)originPointer);
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsAddressGreaterThan<T>(ref readonly T left, ref readonly T right)
		{
			fixed (T* leftPointer = &left)
			fixed (T* rightPointer = &right)
			{
				return leftPointer > rightPointer;
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsAddressLessThan<T>(ref readonly T left, ref readonly T right)
		{
			fixed (T* leftPointer = &left)
			fixed (T* rightPointer = &right)
			{
				return leftPointer < rightPointer;
			}
		}

		// ---- objects ----

		/// <summary>The object as another class, without any check that it is one.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static T As<T>(object? o) where T : class? => *(T*)&o;

		/// <summary>
		/// A reference to the value inside a box. Like in .NET, the box must hold exactly a T
		/// (InvalidCastException) and must not be null (NullReferenceException).
		///
		/// Written in C#, which has no way of producing the 'unbox' instruction that returns this reference:
		/// the box is read as an object with one field of type T, which is how the C emitter lays out a boxed
		/// value (the object header followed by the value).
		/// </summary>
		public static ref T Unbox<T>(object box) where T : struct
		{
			if (box == null) IL2X.Runtime.ThrowHelper.ThrowNullReference();
			if (!(box is T)) IL2X.Runtime.ThrowHelper.ThrowInvalidCast();
			return ref As<BoxedValue<T>>(box)!.Value;
		}

		/// <summary>The layout of a boxed T, see <see cref="Unbox{T}"/>. Never instantiated.</summary>
		private sealed class BoxedValue<T> where T : struct
		{
			internal T Value;

			private BoxedValue() { }
		}

		// ---- copying and filling memory ----
		// .NET compiles these to the cpblk and initblk instructions, whose behaviour is undefined when the blocks
		// overlap. They are calls of memmove and memset here, so overlapping blocks are copied correctly, and
		// the C functions have no alignment requirements: the Unaligned variants are the same code.

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Copy<T>(void* destination, ref readonly T source)
		{
			fixed (T* pointer = &source) *(T*)destination = *pointer;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void Copy<T>(ref T destination, void* source) => destination = *(T*)source;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyBlock(void* destination, void* source, uint byteCount)
		{
			IL2X.Runtime.RuntimeNative.MemoryCopy(destination, source, byteCount);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyBlock(ref byte destination, ref readonly byte source, uint byteCount)
		{
			fixed (byte* to = &destination)
			fixed (byte* from = &source)
			{
				IL2X.Runtime.RuntimeNative.MemoryCopy(to, from, byteCount);
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyBlockUnaligned(void* destination, void* source, uint byteCount)
		{
			IL2X.Runtime.RuntimeNative.MemoryCopy(destination, source, byteCount);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void CopyBlockUnaligned(ref byte destination, ref readonly byte source, uint byteCount)
		{
			fixed (byte* to = &destination)
			fixed (byte* from = &source)
			{
				IL2X.Runtime.RuntimeNative.MemoryCopy(to, from, byteCount);
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void InitBlock(void* startAddress, byte value, uint byteCount)
		{
			MemorySet(startAddress, value, byteCount);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void InitBlock(ref byte startAddress, byte value, uint byteCount)
		{
			fixed (byte* start = &startAddress) MemorySet(start, value, byteCount);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void InitBlockUnaligned(void* startAddress, byte value, uint byteCount)
		{
			MemorySet(startAddress, value, byteCount);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void InitBlockUnaligned(ref byte startAddress, byte value, uint byteCount)
		{
			fixed (byte* start = &startAddress) MemorySet(start, value, byteCount);
		}

		[IL2X.NativeExtern(IL2X.NativeTarget.C, "memset", Header = "<string.h>")]
		private static extern void* MemorySet(void* destination, int value, nuint byteCount);
	}
}
