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
		// Not every processor has an instruction for these sizes. il2x_atomic.c uses the operations of the
		// C compiler where it says that the processor has them, and its own way where it does not.

		public static byte Exchange(ref byte location1, byte value) => RuntimeNative.AtomicExchange(ref location1, value);

		public static sbyte Exchange(ref sbyte location1, sbyte value)
		{
			fixed (sbyte* address = &location1) return (sbyte)RuntimeNative.AtomicExchange(ref *(byte*)address, (byte)value);
		}

		public static short Exchange(ref short location1, short value)
		{
			fixed (short* address = &location1) return (short)RuntimeNative.AtomicExchange(ref *TwoBytes(address), (ushort)value);
		}

		public static ushort Exchange(ref ushort location1, ushort value)
		{
			fixed (ushort* address = &location1) return RuntimeNative.AtomicExchange(ref *TwoBytes(address), value);
		}

		public static byte CompareExchange(ref byte location1, byte value, byte comparand) => RuntimeNative.AtomicCompareExchange(ref location1, value, comparand);

		public static sbyte CompareExchange(ref sbyte location1, sbyte value, sbyte comparand)
		{
			fixed (sbyte* address = &location1) return (sbyte)RuntimeNative.AtomicCompareExchange(ref *(byte*)address, (byte)value, (byte)comparand);
		}

		public static short CompareExchange(ref short location1, short value, short comparand)
		{
			fixed (short* address = &location1) return (short)RuntimeNative.AtomicCompareExchange(ref *TwoBytes(address), (ushort)value, (ushort)comparand);
		}

		public static ushort CompareExchange(ref ushort location1, ushort value, ushort comparand)
		{
			fixed (ushort* address = &location1) return RuntimeNative.AtomicCompareExchange(ref *TwoBytes(address), value, comparand);
		}

		/// <summary>
		/// A variable of 2 bytes that is exchanged. It has to lie at an even address: only some processors
		/// can exchange one that does not in one step.
		/// </summary>
		private static ushort* TwoBytes(void* address)
		{
			if (((nuint)address & 1) != 0) throw new NotSupportedException("The variable of 2 bytes does not lie at an even address.");
			return (ushort*)address;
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
					*(byte*)&result = RuntimeNative.AtomicExchange(ref *(byte*)address, *(byte*)&value);
				}
				else if (sizeof(T) == sizeof(ushort))
				{
					*(ushort*)&result = RuntimeNative.AtomicExchange(ref *TwoBytes(address), *(ushort*)&value);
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
					*(byte*)&result = RuntimeNative.AtomicCompareExchange(ref *(byte*)address, *(byte*)&value, *(byte*)&comparand);
				}
				else if (sizeof(T) == sizeof(ushort))
				{
					*(ushort*)&result = RuntimeNative.AtomicCompareExchange(ref *TwoBytes(address), *(ushort*)&value, *(ushort*)&comparand);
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
