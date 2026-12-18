using IL2X.Runtime;
using System.Runtime.CompilerServices;

namespace System.Threading
{
	/// <summary>
	/// Atomic operations on variables shared between threads, implemented by il2x_atomic.c.
	///
	/// Deviations from .NET:
	/// - The generic forms of Exchange and CompareExchange throw NotSupportedException for value types that
	///   hold references or are not 1, 2, 4 or 8 bytes large. They do not check what else .NET rejects:
	///   other value types of these sizes (structures, Nullable&lt;T&gt;) are exchanged as their bits.
	/// - A variable of 2 bytes has to lie at an even address, which every variable does unless a structure
	///   is packed by hand ([StructLayout(Pack = 1)]); NotSupportedException otherwise.
	/// - MemoryBarrierProcessWide is the barrier of the calling thread only: the runtime has no way of
	///   interrupting the other threads. Code that pairs it with plain reads on other threads (instead of
	///   volatile ones) is not safe here.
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

		public static nuint Exchange(ref nuint location1, nuint value)
		{
			fixed (nuint* address = &location1) return (nuint)RuntimeNative.AtomicExchangePointer((void**)address, (void*)value);
		}

		public static nuint CompareExchange(ref nuint location1, nuint value, nuint comparand)
		{
			fixed (nuint* address = &location1) return (nuint)RuntimeNative.AtomicCompareExchangePointer((void**)address, (void*)value, (void*)comparand);
		}

		// ---- the integers of 1 and 2 bytes (.NET 9) ----
		// Not every processor and C compiler the runtime is built for has an instruction for these sizes, so
		// the variable is replaced as a part of the 4 bytes it lies in: those are read, the part is replaced,
		// and they are stored when they still hold what was read; otherwise again. The bytes beside the
		// variable are stored as they were read and only when no thread changed them, so they never change.
		// The 4 bytes begin at an address that is a multiple of 4, where every memory the variable can lie in
		// has 4 bytes.

		public static byte Exchange(ref byte location1, byte value)
		{
			fixed (byte* address = &location1) return (byte)ExchangePart(address, value, 1);
		}

		public static sbyte Exchange(ref sbyte location1, sbyte value)
		{
			fixed (sbyte* address = &location1) return (sbyte)ExchangePart(address, (byte)value, 1);
		}

		public static short Exchange(ref short location1, short value)
		{
			fixed (short* address = &location1) return (short)ExchangePart(address, (ushort)value, 2);
		}

		public static ushort Exchange(ref ushort location1, ushort value)
		{
			fixed (ushort* address = &location1) return (ushort)ExchangePart(address, value, 2);
		}

		public static byte CompareExchange(ref byte location1, byte value, byte comparand)
		{
			fixed (byte* address = &location1) return (byte)CompareExchangePart(address, value, comparand, 1);
		}

		public static sbyte CompareExchange(ref sbyte location1, sbyte value, sbyte comparand)
		{
			fixed (sbyte* address = &location1) return (sbyte)CompareExchangePart(address, (byte)value, (byte)comparand, 1);
		}

		public static short CompareExchange(ref short location1, short value, short comparand)
		{
			fixed (short* address = &location1) return (short)CompareExchangePart(address, (ushort)value, (ushort)comparand, 2);
		}

		public static ushort CompareExchange(ref ushort location1, ushort value, ushort comparand)
		{
			fixed (ushort* address = &location1) return (ushort)CompareExchangePart(address, value, comparand, 2);
		}

		/// <summary>The 4 bytes a variable of 1 or 2 bytes lies in, and where in their number its bits are.</summary>
		private static int* PartOf(void* address, int size, out int shift)
		{
			int offset = (int)((nuint)address & 3);
			if (offset + size > 4) throw new NotSupportedException("The variable of 2 bytes does not lie at an even address.");
			shift = (BitConverter.IsLittleEndian ? offset : 4 - size - offset) * 8;
			return (int*)((byte*)address - offset);
		}

		private static uint ExchangePart(void* address, uint value, int size)
		{
			int* word = PartOf(address, size, out int shift);
			uint mask = (size == 1 ? 0xFFu : 0xFFFFu) << shift;
			while (true)
			{
				int seen = Volatile.Read(ref *word);
				int replaced = (int)(((uint)seen & ~mask) | (value << shift));
				if (RuntimeNative.AtomicCompareExchange(ref *word, replaced, seen) == seen) return ((uint)seen & mask) >> shift;
			}
		}

		private static uint CompareExchangePart(void* address, uint value, uint comparand, int size)
		{
			int* word = PartOf(address, size, out int shift);
			uint mask = (size == 1 ? 0xFFu : 0xFFFFu) << shift;
			while (true)
			{
				int seen = Volatile.Read(ref *word);
				uint held = ((uint)seen & mask) >> shift;
				if (held != comparand) return held;

				int replaced = (int)(((uint)seen & ~mask) | (value << shift));
				if (RuntimeNative.AtomicCompareExchange(ref *word, replaced, seen) == seen) return held;
			}
		}

		// ---- floating point numbers: exchanged and compared as their bits, like in .NET ----
		// (a variable that holds a NaN is only replaced when the comparand is the same NaN, and 0.0 is not -0.0)

		public static float Exchange(ref float location1, float value)
		{
			int result;
			fixed (float* address = &location1) result = RuntimeNative.AtomicExchange(ref *(int*)address, *(int*)&value);
			return *(float*)&result;
		}

		public static double Exchange(ref double location1, double value)
		{
			long result;
			fixed (double* address = &location1) result = RuntimeNative.AtomicExchange(ref *(long*)address, *(long*)&value);
			return *(double*)&result;
		}

		public static float CompareExchange(ref float location1, float value, float comparand)
		{
			int result;
			fixed (float* address = &location1) result = RuntimeNative.AtomicCompareExchange(ref *(int*)address, *(int*)&value, *(int*)&comparand);
			return *(float*)&result;
		}

		public static double CompareExchange(ref double location1, double value, double comparand)
		{
			long result;
			fixed (double* address = &location1) result = RuntimeNative.AtomicCompareExchange(ref *(long*)address, *(long*)&value, *(long*)&comparand);
			return *(double*)&result;
		}

		// ---- bitwise operations: they return what the variable held before ----

		public static int And(ref int location1, int value)
		{
			int current = location1;
			while (true)
			{
				int previous = RuntimeNative.AtomicCompareExchange(ref location1, current & value, current);
				if (previous == current) return previous;
				current = previous;
			}
		}

		public static int Or(ref int location1, int value)
		{
			int current = location1;
			while (true)
			{
				int previous = RuntimeNative.AtomicCompareExchange(ref location1, current | value, current);
				if (previous == current) return previous;
				current = previous;
			}
		}

		public static long And(ref long location1, long value)
		{
			long current = Read(ref location1);
			while (true)
			{
				long previous = RuntimeNative.AtomicCompareExchange(ref location1, current & value, current);
				if (previous == current) return previous;
				current = previous;
			}
		}

		public static long Or(ref long location1, long value)
		{
			long current = Read(ref location1);
			while (true)
			{
				long previous = RuntimeNative.AtomicCompareExchange(ref location1, current | value, current);
				if (previous == current) return previous;
				current = previous;
			}
		}

		public static uint And(ref uint location1, uint value)
		{
			fixed (uint* address = &location1) return (uint)And(ref *(int*)address, (int)value);
		}

		public static uint Or(ref uint location1, uint value)
		{
			fixed (uint* address = &location1) return (uint)Or(ref *(int*)address, (int)value);
		}

		public static ulong And(ref ulong location1, ulong value)
		{
			fixed (ulong* address = &location1) return (ulong)And(ref *(long*)address, (long)value);
		}

		public static ulong Or(ref ulong location1, ulong value)
		{
			fixed (ulong* address = &location1) return (ulong)Or(ref *(long*)address, (long)value);
		}

		// ---- references ----

		public static object? Exchange(ref object? location1, object? value) => RuntimeNative.AtomicExchangeObject(ref location1, value);

		public static object? CompareExchange(ref object? location1, object? value, object? comparand) => RuntimeNative.AtomicCompareExchangeObject(ref location1, value, comparand);

#pragma warning disable CS8500 // pointers to references: objects never move and a reference is one pointer, whatever its type

		/// <summary>
		/// Stores value in the variable and returns what it held before. T is a reference type or, like in
		/// .NET 9, a value type of 1, 2, 4 or 8 bytes without references (bool, char, int, an enum, ...).
		/// </summary>
		public static T Exchange<T>(ref T location1, T value)
		{
			T result = default!;
			fixed (T* address = &location1)
			{
				// Which branch is taken is known when the method is compiled for a T. The first test is one the
				// compiler decides itself: for a reference type it does not compile the branches after it, so
				// a program that only exchanges references does not get the code for 1 and 2 bytes.
				if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
				{
					// a structure that holds references
					if (default(T) != null) throw new NotSupportedException("The specified type must be a reference type, a primitive type, or an enum type.");

					// stored through a pointer so the result needs no cast back to T, which would be checked at run time
					*(object?*)&result = RuntimeNative.AtomicExchangeObject(ref *(object?*)address, *(object?*)&value);
				}
				else if (sizeof(T) == sizeof(int))
				{
					*(int*)&result = RuntimeNative.AtomicExchange(ref *(int*)address, *(int*)&value);
				}
				else if (sizeof(T) == sizeof(long))
				{
					*(long*)&result = RuntimeNative.AtomicExchange(ref *(long*)address, *(long*)&value);
				}
				else if (sizeof(T) == sizeof(byte))
				{
					*(byte*)&result = (byte)ExchangePart(address, *(byte*)&value, 1);
				}
				else if (sizeof(T) == sizeof(ushort))
				{
					*(ushort*)&result = (ushort)ExchangePart(address, *(ushort*)&value, 2);
				}
				else
				{
					throw new NotSupportedException("The specified type must be a reference type, a primitive type, or an enum type.");
				}
			}
			return result;
		}

		/// <summary>
		/// Stores value in the variable when it holds comparand; references are compared by identity and values
		/// by their bits. Returns what the variable held before. For the types see <see cref="Exchange{T}(ref T, T)"/>.
		/// </summary>
		public static T CompareExchange<T>(ref T location1, T value, T comparand)
		{
			T result = default!;
			fixed (T* address = &location1)
			{
				if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
				{
					if (default(T) != null) throw new NotSupportedException("The specified type must be a reference type, a primitive type, or an enum type.");

					*(object?*)&result = RuntimeNative.AtomicCompareExchangeObject(ref *(object?*)address, *(object?*)&value, *(object?*)&comparand);
				}
				else if (sizeof(T) == sizeof(int))
				{
					*(int*)&result = RuntimeNative.AtomicCompareExchange(ref *(int*)address, *(int*)&value, *(int*)&comparand);
				}
				else if (sizeof(T) == sizeof(long))
				{
					*(long*)&result = RuntimeNative.AtomicCompareExchange(ref *(long*)address, *(long*)&value, *(long*)&comparand);
				}
				else if (sizeof(T) == sizeof(byte))
				{
					*(byte*)&result = (byte)CompareExchangePart(address, *(byte*)&value, *(byte*)&comparand, 1);
				}
				else if (sizeof(T) == sizeof(ushort))
				{
					*(ushort*)&result = (ushort)CompareExchangePart(address, *(ushort*)&value, *(ushort*)&comparand, 2);
				}
				else
				{
					throw new NotSupportedException("The specified type must be a reference type, a primitive type, or an enum type.");
				}
			}
			return result;
		}

#pragma warning restore CS8500

		/// <summary>Makes the processor finish pending reads and writes of memory in program order.</summary>
		public static void MemoryBarrier() => RuntimeNative.AtomicMemoryBarrier();

		/// <summary>The same as <see cref="MemoryBarrier"/>; see the deviations of the class.</summary>
		public static void MemoryBarrierProcessWide() => RuntimeNative.AtomicMemoryBarrier();
	}
}
