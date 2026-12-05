using IL2X.Runtime;

namespace System.Threading
{
	/// <summary>
	/// Atomic operations on variables shared between threads, implemented by il2x_atomic.c.
	///
	/// Deviation from .NET: only int, uint, long, ulong, nint and references are supported (no smaller
	/// integers, float or double).
	/// </summary>
	public static unsafe class Interlocked
	{
		public static int Increment(ref int location) => RuntimeNative.AtomicAdd(ref location, 1);
		public static long Increment(ref long location) => RuntimeNative.AtomicAdd(ref location, 1);
		public static int Decrement(ref int location) => RuntimeNative.AtomicAdd(ref location, -1);
		public static long Decrement(ref long location) => RuntimeNative.AtomicAdd(ref location, -1);

		/// <summary>Adds value to the variable and returns the sum.</summary>
		public static int Add(ref int location1, int value) => RuntimeNative.AtomicAdd(ref location1, value);

		/// <summary>Adds value to the variable and returns the sum.</summary>
		public static long Add(ref long location1, long value) => RuntimeNative.AtomicAdd(ref location1, value);

		/// <summary>Stores value in the variable and returns what it held before.</summary>
		public static int Exchange(ref int location1, int value) => RuntimeNative.AtomicExchange(ref location1, value);

		/// <summary>Stores value in the variable and returns what it held before.</summary>
		public static long Exchange(ref long location1, long value) => RuntimeNative.AtomicExchange(ref location1, value);

		/// <summary>Stores value in the variable when it holds comparand. Returns what it held before.</summary>
		public static int CompareExchange(ref int location1, int value, int comparand) => RuntimeNative.AtomicCompareExchange(ref location1, value, comparand);

		/// <summary>Stores value in the variable when it holds comparand. Returns what it held before.</summary>
		public static long CompareExchange(ref long location1, long value, long comparand) => RuntimeNative.AtomicCompareExchange(ref location1, value, comparand);

		/// <summary>Reads a 64 bit variable in one piece, also on 32 bit processors.</summary>
		public static long Read(ref readonly long location)
		{
			fixed (long* address = &location) return RuntimeNative.AtomicCompareExchange(ref *address, 0, 0);
		}

		// ---- unsigned integers: the same operations on the same bits ----

		public static uint Increment(ref uint location) => Add(ref location, 1);
		public static ulong Increment(ref ulong location) => Add(ref location, 1);
		public static uint Decrement(ref uint location) => Add(ref location, uint.MaxValue);
		public static ulong Decrement(ref ulong location) => Add(ref location, ulong.MaxValue);

		public static uint Add(ref uint location1, uint value)
		{
			fixed (uint* address = &location1) return (uint)RuntimeNative.AtomicAdd(ref *(int*)address, (int)value);
		}

		public static ulong Add(ref ulong location1, ulong value)
		{
			fixed (ulong* address = &location1) return (ulong)RuntimeNative.AtomicAdd(ref *(long*)address, (long)value);
		}

		public static uint Exchange(ref uint location1, uint value)
		{
			fixed (uint* address = &location1) return (uint)RuntimeNative.AtomicExchange(ref *(int*)address, (int)value);
		}

		public static ulong Exchange(ref ulong location1, ulong value)
		{
			fixed (ulong* address = &location1) return (ulong)RuntimeNative.AtomicExchange(ref *(long*)address, (long)value);
		}

		public static uint CompareExchange(ref uint location1, uint value, uint comparand)
		{
			fixed (uint* address = &location1) return (uint)RuntimeNative.AtomicCompareExchange(ref *(int*)address, (int)value, (int)comparand);
		}

		public static ulong CompareExchange(ref ulong location1, ulong value, ulong comparand)
		{
			fixed (ulong* address = &location1) return (ulong)RuntimeNative.AtomicCompareExchange(ref *(long*)address, (long)value, (long)comparand);
		}

		public static ulong Read(ref readonly ulong location)
		{
			fixed (ulong* address = &location) return (ulong)RuntimeNative.AtomicCompareExchange(ref *(long*)address, 0, 0);
		}

		// ---- pointer sized integers ----

		public static nint Exchange(ref nint location1, nint value)
		{
			fixed (nint* address = &location1) return (nint)RuntimeNative.AtomicExchangePointer((void**)address, (void*)value);
		}

		public static nint CompareExchange(ref nint location1, nint value, nint comparand)
		{
			fixed (nint* address = &location1) return (nint)RuntimeNative.AtomicCompareExchangePointer((void**)address, (void*)value, (void*)comparand);
		}

		// ---- references ----

		public static object? Exchange(ref object? location1, object? value) => RuntimeNative.AtomicExchangeObject(ref location1, value);

		public static object? CompareExchange(ref object? location1, object? value, object? comparand) => RuntimeNative.AtomicCompareExchangeObject(ref location1, value, comparand);

#pragma warning disable CS8500 // pointers to references: objects never move and a reference is one pointer, whatever its type

		public static T Exchange<T>(ref T location1, T value) where T : class?
		{
			T result = default!;
			fixed (T* address = &location1)
			{
				// stored through a pointer so the result needs no cast back to T, which would be checked at run time
				*(object?*)&result = RuntimeNative.AtomicExchangeObject(ref *(object?*)address, value);
			}
			return result;
		}

		public static T CompareExchange<T>(ref T location1, T value, T comparand) where T : class?
		{
			T result = default!;
			fixed (T* address = &location1)
			{
				*(object?*)&result = RuntimeNative.AtomicCompareExchangeObject(ref *(object?*)address, value, comparand);
			}
			return result;
		}

#pragma warning restore CS8500

		/// <summary>Makes the processor finish pending reads and writes of memory in program order.</summary>
		public static void MemoryBarrier() => RuntimeNative.AtomicMemoryBarrier();
	}
}
