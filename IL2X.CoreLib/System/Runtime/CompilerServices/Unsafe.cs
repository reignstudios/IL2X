#pragma warning disable CS8500 // pointers to managed types: objects never move, so references can be treated like native pointers

namespace System.Runtime.CompilerServices
{
	/// <summary>
	/// Operations on references that bypass the type system.
	///
	/// Deviation from .NET: only the members below exist. They are written in C#: objects never move in IL2X, so
	/// a reference can be turned into a pointer and back.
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

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void* AsPointer<T>(ref T value)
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
	}
}
