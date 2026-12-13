using IL2X;

namespace System.Threading
{
	/// <summary>
	/// Reads and writes of variables that other threads change without a lock.
	///
	/// A volatile read sees what any thread wrote last and is done where the program says: the C compiler
	/// cannot move it out of a loop or reuse an earlier value. A volatile write is visible to the volatile
	/// reads of all threads that follow it, together with everything the thread wrote before. On processors
	/// that reorder memory operations freely (ARM, RISC-V, PowerPC) these are loads with acquire and stores
	/// with release ordering; on x86 and x64 ordinary loads and stores have that order and only the compiler
	/// has to be kept from optimizing. See il2x_atomic.h.
	///
	/// The compiler turns reads and writes of fields declared volatile (the volatile. prefix of IL) into calls
	/// of these methods.
	///
	/// In a program that never starts a thread they are plain reads and writes.
	///
	/// Deviations from .NET:
	/// - 64 bit values are read and written in one piece on 32 bit processors as well.
	/// - ReadBarrier and WriteBarrier are full memory barriers.
	/// </summary>
	public static unsafe class Volatile
	{
		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_U8", Header = "il2x_atomic.h")]
		public static extern bool Read(ref readonly bool location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_I8", Header = "il2x_atomic.h")]
		public static extern sbyte Read(ref readonly sbyte location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_U8", Header = "il2x_atomic.h")]
		public static extern byte Read(ref readonly byte location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_I16", Header = "il2x_atomic.h")]
		public static extern short Read(ref readonly short location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_U16", Header = "il2x_atomic.h")]
		public static extern ushort Read(ref readonly ushort location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_I32", Header = "il2x_atomic.h")]
		public static extern int Read(ref readonly int location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_U32", Header = "il2x_atomic.h")]
		public static extern uint Read(ref readonly uint location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_I64", Header = "il2x_atomic.h")]
		public static extern long Read(ref readonly long location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_U64", Header = "il2x_atomic.h")]
		public static extern ulong Read(ref readonly ulong location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_NATIVE_INT", Header = "il2x_atomic.h")]
		public static extern nint Read(ref readonly nint location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_NATIVE_UINT", Header = "il2x_atomic.h")]
		public static extern nuint Read(ref readonly nuint location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_F32", Header = "il2x_atomic.h")]
		public static extern float Read(ref readonly float location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_F64", Header = "il2x_atomic.h")]
		public static extern double Read(ref readonly double location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_U8", Header = "il2x_atomic.h")]
		public static extern void Write(ref bool location, bool value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_I8", Header = "il2x_atomic.h")]
		public static extern void Write(ref sbyte location, sbyte value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_U8", Header = "il2x_atomic.h")]
		public static extern void Write(ref byte location, byte value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_I16", Header = "il2x_atomic.h")]
		public static extern void Write(ref short location, short value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_U16", Header = "il2x_atomic.h")]
		public static extern void Write(ref ushort location, ushort value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_I32", Header = "il2x_atomic.h")]
		public static extern void Write(ref int location, int value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_U32", Header = "il2x_atomic.h")]
		public static extern void Write(ref uint location, uint value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_I64", Header = "il2x_atomic.h")]
		public static extern void Write(ref long location, long value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_U64", Header = "il2x_atomic.h")]
		public static extern void Write(ref ulong location, ulong value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_NATIVE_INT", Header = "il2x_atomic.h")]
		public static extern void Write(ref nint location, nint value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_NATIVE_UINT", Header = "il2x_atomic.h")]
		public static extern void Write(ref nuint location, nuint value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_F32", Header = "il2x_atomic.h")]
		public static extern void Write(ref float location, float value);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_F64", Header = "il2x_atomic.h")]
		public static extern void Write(ref double location, double value);

		// ---- references ----

		/// <summary>The volatile read of a reference of any type; also what the compiler calls for volatile fields of reference types.</summary>
		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_READ_POINTER", Header = "il2x_atomic.h")]
		internal static extern object? ReadObject(ref object? location);

		[NativeExtern(NativeTarget.C, "IL2X_VOLATILE_WRITE_POINTER", Header = "il2x_atomic.h")]
		internal static extern void WriteObject(ref object? location, object? value);

#pragma warning disable CS8500 // pointers to references: objects never move and a reference is one pointer, whatever its type

		public static T Read<T>(ref readonly T location) where T : class?
		{
			T result = default!;
			fixed (T* address = &location)
			{
				// stored through a pointer so the result needs no cast back to T, which would be checked at run time
				*(object?*)&result = ReadObject(ref *(object?*)address);
			}
			return result;
		}

		public static void Write<T>(ref T location, T value) where T : class?
		{
			fixed (T* address = &location)
			{
				WriteObject(ref *(object?*)address, value);
			}
		}

#pragma warning restore CS8500

		/// <summary>Keeps reads that follow from being done before reads and writes that precede. A full barrier here.</summary>
		public static void ReadBarrier() => Interlocked.MemoryBarrier();

		/// <summary>Keeps writes that follow from being done before reads and writes that precede. A full barrier here.</summary>
		public static void WriteBarrier() => Interlocked.MemoryBarrier();
	}
}
